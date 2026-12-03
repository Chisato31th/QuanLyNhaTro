using Microsoft.EntityFrameworkCore;
using QuanLyNhaTro.Data;
using QuanLyNhaTro.Helpers;
using QuanLyNhaTro.Models.Entities;
using QuanLyNhaTro.Models.ViewModels;

namespace QuanLyNhaTro.Services;

/// <summary>
/// Lập hóa đơn tiền phòng. Công thức tính đặt tại <see cref="TinhAsync"/> và dùng chung cho lập lẻ và lập hàng loạt:
///   PHONG  = 1 × HopDong.GiaThue
///   DIEN   = (CS mới − CS cũ) × DonGia hiện tại của dịch vụ DIEN
///   NUOC   = (CS mới − CS cũ) × DonGia hiện tại của dịch vụ NUOC
///   DICHVU = SoLuong × DonGia cho mỗi HopDong_DichVu có DichVu.DangApDung = 1 và CachTinh &lt;&gt; 'TheoChiSo'
///   TongTien = tổng các khoản − GiamTru
/// Đơn giá được lưu ("chụp") vào ChiTietHoaDon nên hóa đơn cũ không bị ảnh hưởng khi đổi giá.
/// </summary>
public interface IHoaDonService
{
    Task<KetQuaTinhHoaDon> TinhAsync(int maHopDong, int thang, int nam);
    Task<KetQua<int>> LapAsync(HoaDonTaoVM vm);
    Task<List<HopDong>> HopDongCoTheLapAsync();
    Task<HoaDonHangLoatVM> XemTruocHangLoatAsync(int thang, int nam);
    Task<KetQua> LapHangLoatAsync(int thang, int nam, List<int> maHopDongs, DateTime? hanThanhToan);
    Task<HoaDonIndexVM> DanhSachAsync(HoaDonLocVM loc);
    Task<HoaDonChiTietVM?> ChiTietAsync(int id);
    Task<HoaDonSuaVM?> LaySuaAsync(int id);
    Task<KetQua> SuaAsync(HoaDonSuaVM vm);
    Task<KetQua> HuyAsync(int id, string nguoi);
}

public class HoaDonService : IHoaDonService
{
    private readonly QuanLyNhaTroContext _db;
    public HoaDonService(QuanLyNhaTroContext db) => _db = db;

    private static readonly string[] ThuTuKhoan = { LoaiKhoan.PHONG, LoaiKhoan.DIEN, LoaiKhoan.NUOC, LoaiKhoan.DICHVU, LoaiKhoan.KHAC };
    public static int ThuTu(string loai) => Array.IndexOf(ThuTuKhoan, loai);

    // ===================== CÔNG THỨC TÍNH (dùng chung) =====================

    public async Task<KetQuaTinhHoaDon> TinhAsync(int maHopDong, int thang, int nam)
    {
        var hd =await _db.HopDongs.AsNoTracking()
            .Include(h => h.Phong).Include(h => h.KhachDaiDien)
            .Include(h => h.HopDong_DichVus).ThenInclude(x => x.DichVu)
            .AsSplitQuery()
            .FirstOrDefaultAsync(h => h.MaHopDong == maHopDong);
        KetQuaTinhHoaDon Loi(string loi, string loai = KetQuaTinhHoaDon.LoiKhac) => new() { Loi = loi, LoaiLoi = loai };

        if (hd == null) return Loi("Không tìm thấy hợp đồng.");
        if (hd.TrangThai == TrangThaiHopDong.DaHuy) return Loi($"Hợp đồng {hd.SoHopDong} đã bị hủy.");
        if (thang < 1 || thang > 12) return Loi("Tháng không hợp lệ.");
        var ky = Ky.SoKy(thang, nam);
        if (ky < Ky.SoKy(hd.NgayBatDau.Month, hd.NgayBatDau.Year))
            return Loi($"Kỳ {DinhDang.Ky(thang, nam)} trước tháng bắt đầu hợp đồng ({DinhDang.Ngay(hd.NgayBatDau)}).");
        if (hd.NgayTraPhong.HasValue && hd.NgayTraPhong.Value < Ky.DauKy(thang, nam))
            return Loi($"Hợp đồng đã trả phòng ngày {DinhDang.Ngay(hd.NgayTraPhong)}, trước kỳ {DinhDang.Ky(thang, nam)}.");
        if (Ky.LaTuongLai(thang, nam)) return Loi($"Không lập hóa đơn cho kỳ ở tương lai ({DinhDang.Ky(thang, nam)}).");

        // Không lập trùng (trừ hóa đơn đã hủy)
        var daCo = await _db.HoaDons.AsNoTracking()
            .FirstOrDefaultAsync(h => h.MaHopDong == maHopDong && h.Thang == thang && h.Nam == nam && h.TrangThai != TrangThaiHoaDon.DaHuy);
        if (daCo != null)
            return new KetQuaTinhHoaDon { Loi = $"Hợp đồng {hd.SoHopDong} đã có hóa đơn {daCo.SoHoaDon} cho kỳ {DinhDang.Ky(thang, nam)}.", LoaiLoi = KetQuaTinhHoaDon.LoiDaCoHoaDon, HoaDonDaCo = daCo };

        // Bắt buộc có chỉ số điện nước của kỳ
        var cs = await _db.ChiSoDienNuocs.AsNoTracking().FirstOrDefaultAsync(c => c.MaPhong == hd.MaPhong && c.Thang == thang && c.Nam == nam);
        if (cs == null)
            return Loi($"Phòng {hd.Phong.TenPhong} chưa có chỉ số điện nước kỳ {DinhDang.Ky(thang, nam)}.", KetQuaTinhHoaDon.LoiThieuChiSo);

        var dien = await _db.DichVus.AsNoTracking().FirstOrDefaultAsync(d => d.MaCode == DichVuBatBuoc.DIEN);
        var nuoc = await _db.DichVus.AsNoTracking().FirstOrDefaultAsync(d => d.MaCode == DichVuBatBuoc.NUOC);
        if (dien == null || nuoc == null) return Loi("Thiếu cấu hình dịch vụ DIEN hoặc NUOC.");

        var kq = new HoaDonDuKienVM
        {
            MaHopDong = hd.MaHopDong, SoHopDong = hd.SoHopDong, MaPhong = hd.MaPhong, TenPhong = hd.Phong.TenPhong,
            NguoiDaiDien = hd.KhachDaiDien.HoTen, Thang = thang, Nam = nam
        };
        // PHONG = 1 × giá thuê trong hợp đồng (tháng đầu/cuối vẫn tính đủ tháng)
        kq.Dongs.Add(new ChiTietHoaDon { LoaiKhoan = LoaiKhoan.PHONG, NoiDung = $"Tiền phòng tháng {thang}/{nam}", SoLuong = 1, DonGia = hd.GiaThue, ThanhTien = hd.GiaThue });
        // DIEN, NUOC theo chỉ số × đơn giá hiện tại
        var kwh = cs.ChiSoDienMoi - cs.ChiSoDienCu;
        kq.Dongs.Add(new ChiTietHoaDon { LoaiKhoan = LoaiKhoan.DIEN, MaDichVu = dien.MaDichVu, NoiDung = $"Tiền điện (CS cũ {cs.ChiSoDienCu} - CS mới {cs.ChiSoDienMoi})", SoLuong = kwh, DonGia = dien.DonGia, ThanhTien = kwh * dien.DonGia });
        var m3 = cs.ChiSoNuocMoi - cs.ChiSoNuocCu;
        kq.Dongs.Add(new ChiTietHoaDon { LoaiKhoan = LoaiKhoan.NUOC, MaDichVu = nuoc.MaDichVu, NoiDung = $"Tiền nước (CS cũ {cs.ChiSoNuocCu} - CS mới {cs.ChiSoNuocMoi})", SoLuong = m3, DonGia = nuoc.DonGia, ThanhTien = m3 * nuoc.DonGia });
        // DICHVU: dịch vụ đăng ký, đang áp dụng, không tính theo chỉ số
        foreach (var x in hd.HopDong_DichVus.Where(x => x.DichVu.DangApDung && x.DichVu.CachTinh != CachTinhDichVu.TheoChiSo).OrderBy(x => x.MaDichVu))
            kq.Dongs.Add(new ChiTietHoaDon { LoaiKhoan = LoaiKhoan.DICHVU, MaDichVu = x.MaDichVu, NoiDung = x.DichVu.TenDichVu, SoLuong = x.SoLuong, DonGia = x.DichVu.DonGia, ThanhTien = x.SoLuong * x.DichVu.DonGia });

        return new KetQuaTinhHoaDon { DuLieu = kq };
    }

    /// <summary>Tạo entity HoaDon từ bản tính (chưa lưu).</summary>
    private static HoaDon TaoHoaDon(HoaDonDuKienVM d, string soHoaDon, DateTime han, decimal giamTru, string? ghiChu)
    {
        var h = new HoaDon
        {
            SoHoaDon = soHoaDon, MaHopDong = d.MaHopDong, MaPhong = d.MaPhong, Thang = d.Thang, Nam = d.Nam,
            NgayLap = DateTime.Today, HanThanhToan = han,
            TienPhong = d.TienPhong, TienDien = d.TienDien, TienNuoc = d.TienNuoc, TienDichVu = d.TienDichVu,
            GiamTru = giamTru, TongTien = d.TongCong - giamTru, DaThanhToan = 0,
            TrangThai = TrangThaiHoaDon.ChuaThanhToan,
            GhiChu = string.IsNullOrWhiteSpace(ghiChu) ? null : ghiChu.Trim()
        };
        foreach (var c in d.Dongs) h.ChiTietHoaDons.Add(c);
        return h;
    }

    /// <summary>SoHoaDon = "HD" + yyyyMM + "-" + TenPhong; nếu trùng (hóa đơn cũ đã hủy) thì thêm hậu tố -2, -3...</summary>
    private async Task<string> SinhSoHoaDonAsync(HoaDonDuKienVM d, ISet<string> daDung)
    {
        var goc = $"HD{d.Nam:0000}{d.Thang:00}-{d.TenPhong}";
        var ton = (await _db.HoaDons.Where(h => h.SoHoaDon.StartsWith(goc)).Select(h => h.SoHoaDon).ToListAsync()).ToHashSet();
        ton.UnionWith(daDung);
        var so = goc; var i = 2;
        while (ton.Contains(so)) so = $"{goc}-{i++}";
        daDung.Add(so);
        return so;
    }

    // ===================== LẬP LẺ =====================

    public Task<List<HopDong>> HopDongCoTheLapAsync()
        => _db.HopDongs.AsNoTracking().Include(h => h.Phong).Include(h => h.KhachDaiDien)
            .Where(h => h.TrangThai != TrangThaiHopDong.DaHuy)
            .OrderBy(h => h.TrangThai == TrangThaiHopDong.HieuLuc ? 0 : 1).ThenBy(h => h.Phong.TenPhong)
            .ToListAsync();

    public async Task<KetQua<int>> LapAsync(HoaDonTaoVM vm)
    {
        var tinh = await TinhAsync(vm.MaHopDong!.Value, vm.Thang, vm.Nam);
        if (!tinh.ThanhCong) return KetQua<int>.Loi(tinh.Loi!);
        var d = tinh.DuLieu!;
        if (vm.GiamTru < 0 || vm.GiamTru > d.TongCong)
            return KetQua<int>.Loi($"Giảm trừ phải từ 0 đến {DinhDang.Tien(d.TongCong)}.", nameof(vm.GiamTru));
        var han = (vm.HanThanhToan ?? Ky.HanMacDinh(vm.Thang, vm.Nam)).Date;
        if (han < Ky.DauKy(vm.Thang, vm.Nam)) return KetQua<int>.Loi("Hạn thanh toán không được trước đầu kỳ hóa đơn.", nameof(vm.HanThanhToan));

        await using var tx = await _db.Database.BeginTransactionAsync();
        var so = await SinhSoHoaDonAsync(d, new HashSet<string>());
        var h = TaoHoaDon(d, so, han, vm.GiamTru, vm.GhiChu);
        _db.HoaDons.Add(h);
        try
        {
            await _db.SaveChangesAsync();
            await tx.CommitAsync();
        }
        catch (DbUpdateException)
        {
            await tx.RollbackAsync();
            return KetQua<int>.Loi("Không lưu được hóa đơn (có thể hóa đơn kỳ này vừa được lập). Vui lòng kiểm tra lại.");
        }
        return KetQua<int>.Ok(h.MaHoaDon, $"Đã lập hóa đơn {h.SoHoaDon}, tổng tiền {DinhDang.Tien(h.TongTien)}.");
    }

    // ===================== LẬP HÀNG LOẠT =====================

    public async Task<HoaDonHangLoatVM> XemTruocHangLoatAsync(int thang, int nam)
    {
        var vm = new HoaDonHangLoatVM { Thang = thang, Nam = nam, HanThanhToan = Ky.HanMacDinh(thang, nam), LaTuongLai = Ky.LaTuongLai(thang, nam) };
        if (vm.LaTuongLai) return vm;
        var hopDongs = await _db.HopDongs.AsNoTracking().Include(h => h.Phong).Include(h => h.KhachDaiDien)
            .HieuLucTrongKy(thang, nam).OrderBy(h => h.Phong.TenPhong).ToListAsync();
        foreach (var hd in hopDongs)
        {
            var kq = await TinhAsync(hd.MaHopDong, thang, nam);
            if (kq.ThanhCong) vm.SeLap.Add(kq.DuLieu!);
            else if (kq.LoaiLoi == KetQuaTinhHoaDon.LoiDaCoHoaDon) vm.DaCo.Add((hd, kq.HoaDonDaCo!));
            else if (kq.LoaiLoi == KetQuaTinhHoaDon.LoiThieuChiSo) vm.ThieuChiSo.Add((hd, kq.Loi!));
            else vm.LoiKhac.Add((hd, kq.Loi!));
        }
        return vm;
    }

    public async Task<KetQua> LapHangLoatAsync(int thang, int nam, List<int> maHopDongs, DateTime? hanThanhToan)
    {
        if (maHopDongs.Count == 0) return KetQua.Loi("Chưa chọn hợp đồng nào để lập hóa đơn.");
        var han = (hanThanhToan ?? Ky.HanMacDinh(thang, nam)).Date;
        if (han < Ky.DauKy(thang, nam)) return KetQua.Loi("Hạn thanh toán không được trước đầu kỳ hóa đơn.");

        await using var tx = await _db.Database.BeginTransactionAsync();
        var daDung = new HashSet<string>();
        var lap = new List<HoaDon>();
        var boQua = new List<string>();
        foreach (var ma in maHopDongs.Distinct())
        {
            var kq = await TinhAsync(ma, thang, nam);
            if (!kq.ThanhCong) { boQua.Add(kq.Loi!); continue; }
            var h = TaoHoaDon(kq.DuLieu!, await SinhSoHoaDonAsync(kq.DuLieu!, daDung), han, 0, null);
            _db.HoaDons.Add(h);
            lap.Add(h);
        }
        if (lap.Count == 0) return KetQua.Loi("Không lập được hóa đơn nào. " + string.Join(" ", boQua));
        try
        {
            await _db.SaveChangesAsync();
            await tx.CommitAsync();
        }
        catch (DbUpdateException)
        {
            await tx.RollbackAsync();
            return KetQua.Loi("Lỗi khi lưu hóa đơn hàng loạt, không có hóa đơn nào được lập. Vui lòng thử lại.");
        }
        var msg = $"Đã lập {lap.Count} hóa đơn kỳ {DinhDang.Ky(thang, nam)}, tổng {DinhDang.Tien(lap.Sum(h => h.TongTien))}.";
        if (boQua.Count > 0) msg += $" Bỏ qua {boQua.Count}: " + string.Join(" ", boQua);
        return KetQua.Ok(msg);
    }

    // ===================== DANH SÁCH / CHI TIẾT =====================

    public async Task<HoaDonIndexVM> DanhSachAsync(HoaDonLocVM loc)
    {
        var homNay = DateTime.Today;
        var q = _db.HoaDons.AsNoTracking().Include(h => h.Phong).Include(h => h.HopDong).ThenInclude(x => x.KhachDaiDien).AsQueryable();
        if (loc.Thang.HasValue) q = q.Where(h => h.Thang == loc.Thang);
        if (loc.Nam.HasValue) q = q.Where(h => h.Nam == loc.Nam);
        if (loc.MaPhong.HasValue) q = q.Where(h => h.MaPhong == loc.MaPhong);
        if (loc.TrangThai == "QuaHan")
            q = q.Where(h => (h.TrangThai == TrangThaiHoaDon.ChuaThanhToan || h.TrangThai == TrangThaiHoaDon.ThanhToanMotPhan) && h.HanThanhToan < homNay);
        else if (loc.TrangThai == "ConNo")
            q = q.Where(h => h.TrangThai == TrangThaiHoaDon.ChuaThanhToan || h.TrangThai == TrangThaiHoaDon.ThanhToanMotPhan);
        else if (!string.IsNullOrEmpty(loc.TrangThai))
            q = q.Where(h => h.TrangThai == loc.TrangThai);

        var tong = q.Where(h => h.TrangThai != TrangThaiHoaDon.DaHuy);
        return new HoaDonIndexVM
        {
            Loc = loc,
            Phongs = await _db.Phongs.AsNoTracking().OrderBy(p => p.TenPhong).ToListAsync(),
            TongTien = await tong.SumAsync(h => (decimal?)h.TongTien) ?? 0,
            TongDaThu = await tong.SumAsync(h => (decimal?)h.DaThanhToan) ?? 0,
            Trang = await DanhSachTrang<HoaDon>.TaoAsync(
                q.OrderByDescending(h => h.Nam).ThenByDescending(h => h.Thang).ThenBy(h => h.Phong.TenPhong).ThenByDescending(h => h.MaHoaDon), loc.Trang)
        };
    }

    public async Task<HoaDonChiTietVM?> ChiTietAsync(int id)
    {
        var h = await _db.HoaDons.AsNoTracking()
            .Include(x => x.Phong)
            .Include(x => x.HopDong).ThenInclude(x => x.KhachDaiDien)
            .Include(x => x.ChiTietHoaDons)
            .Include(x => x.ThanhToans)
            .AsSplitQuery()
            .FirstOrDefaultAsync(x => x.MaHoaDon == id);
        if (h == null) return null;
        var vm = new HoaDonChiTietVM
        {
            HoaDon = h,
            Dongs = h.ChiTietHoaDons.OrderBy(c => ThuTu(c.LoaiKhoan)).ThenBy(c => c.MaChiTiet).ToList(),
            ThanhToans = h.ThanhToans.OrderBy(t => t.NgayThanhToan).ThenBy(t => t.MaThanhToan).ToList()
        };
        vm.FormThu = new ThanhToanFormVM { MaHoaDon = h.MaHoaDon, SoTien = vm.ConNo, NgayThanhToan = DateTime.Today, PhuongThuc = PhuongThucThanhToan.TienMat };
        return vm;
    }

    // ===================== SỬA / HỦY =====================

    public async Task<HoaDonSuaVM?> LaySuaAsync(int id)
    {
        var h = await _db.HoaDons.AsNoTracking().FirstOrDefaultAsync(x => x.MaHoaDon == id);
        if (h == null) return null;
        return new HoaDonSuaVM
        {
            MaHoaDon = h.MaHoaDon, SoHoaDon = h.SoHoaDon, NgayLap = h.NgayLap,
            TongCacKhoan = h.TienPhong + h.TienDien + h.TienNuoc + h.TienDichVu,
            GiamTru = h.GiamTru, HanThanhToan = h.HanThanhToan, GhiChu = h.GhiChu
        };
    }

    public async Task<KetQua> SuaAsync(HoaDonSuaVM vm)
    {
        var h = await _db.HoaDons.Include(x => x.ThanhToans).FirstOrDefaultAsync(x => x.MaHoaDon == vm.MaHoaDon);
        if (h == null) return KetQua.Loi("Không tìm thấy hóa đơn.");
        if (h.TrangThai == TrangThaiHoaDon.DaHuy) return KetQua.Loi("Hóa đơn đã hủy, không thể sửa.");
        if (h.DaThanhToan > 0 || h.ThanhToans.Count > 0) return KetQua.Loi("Hóa đơn đã có thanh toán nên không được sửa.");
        var tongKhoan = h.TienPhong + h.TienDien + h.TienNuoc + h.TienDichVu;
        if (vm.GiamTru!.Value > tongKhoan) return KetQua.Loi($"Giảm trừ không được lớn hơn tổng các khoản ({DinhDang.Tien(tongKhoan)}).", nameof(vm.GiamTru));
        if (vm.HanThanhToan!.Value.Date < Ky.DauKy(h.Thang, h.Nam)) return KetQua.Loi("Hạn thanh toán không được trước đầu kỳ hóa đơn.", nameof(vm.HanThanhToan));

        await using var tx = await _db.Database.BeginTransactionAsync();
        h.GiamTru = vm.GiamTru.Value;
        h.HanThanhToan = vm.HanThanhToan.Value.Date;
        h.GhiChu = string.IsNullOrWhiteSpace(vm.GhiChu) ? null : vm.GhiChu.Trim();
        h.TongTien = tongKhoan - h.GiamTru;   // tính lại tổng tiền
        await _db.SaveChangesAsync();
        await tx.CommitAsync();
        return KetQua.Ok($"Đã cập nhật hóa đơn {h.SoHoaDon}. Tổng tiền mới: {DinhDang.Tien(h.TongTien)}.");
    }

    public async Task<KetQua> HuyAsync(int id, string nguoi)
    {
        var h = await _db.HoaDons.Include(x => x.ThanhToans).FirstOrDefaultAsync(x => x.MaHoaDon == id);
        if (h == null) return KetQua.Loi("Không tìm thấy hóa đơn.");
        if (h.TrangThai == TrangThaiHoaDon.DaHuy) return KetQua.Loi("Hóa đơn đã bị hủy trước đó.");
        if (h.DaThanhToan != 0 || h.ThanhToans.Count > 0) return KetQua.Loi("Chỉ hủy được hóa đơn chưa thu tiền. Hãy xóa các phiếu thu trước.");
        h.TrangThai = TrangThaiHoaDon.DaHuy;
        var ghi = $"Hủy ngày {DinhDang.Ngay(DateTime.Today)} ({nguoi})";
        h.GhiChu = string.IsNullOrWhiteSpace(h.GhiChu) ? ghi : (h.GhiChu + " | " + ghi)[..Math.Min(500, h.GhiChu.Length + 3 + ghi.Length)];
        await _db.SaveChangesAsync();
        return KetQua.Ok($"Đã hủy hóa đơn {h.SoHoaDon}. Có thể sửa chỉ số và lập lại hóa đơn kỳ này.");
    }
}
