using Microsoft.EntityFrameworkCore;
using QuanLyNhaTro.Data;
using QuanLyNhaTro.Helpers;
using QuanLyNhaTro.Models.Entities;
using QuanLyNhaTro.Models.ViewModels;

namespace QuanLyNhaTro.Services;

/// <summary>Nghiệp vụ hợp đồng: tạo, người ở, dịch vụ, gia hạn, kết thúc, hủy.</summary>
public interface IHopDongService
{
    Task<HopDongIndexVM> DanhSachAsync(string? trangThai, string? tuKhoa, int trang);
    Task<HopDongTaoVM> ChuanBiTaoAsync(int? maPhong);
    Task NapDanhMucTaoAsync(HopDongTaoVM vm);
    Task<KetQua<int>> TaoAsync(HopDongTaoVM vm);
    Task<HopDongChiTietVM?> ChiTietAsync(int id);
    Task<HopDong?> LayDayDuAsync(int id);
    Task<KetQua> ThemNguoiAsync(int maHopDong, int maKhachThue, DateTime? ngayVao);
    Task<KetQua> GhiNgayRaAsync(int maHopDong, int maKhachThue, DateTime? ngayRa);
    Task<HopDongDichVuVM?> LayDichVuAsync(int id);
    Task<KetQua> CapNhatDichVuAsync(HopDongDichVuVM vm);
    Task<GiaHanVM?> ChuanBiGiaHanAsync(int id);
    Task<KetQua> GiaHanAsync(GiaHanVM vm, string nguoi);
    Task<KetThucVM?> ChuanBiKetThucAsync(int id, DateTime? ngayTra);
    Task<KetQua> KetThucAsync(KetThucVM vm, string nguoi);
    Task<KetQua> HuyAsync(int id, string nguoi);
}

public class HopDongService : IHopDongService
{
    public const int SoNgayCanhBaoHetHan = 30;
    private readonly QuanLyNhaTroContext _db;
    public HopDongService(QuanLyNhaTroContext db) => _db = db;

    private IQueryable<HopDong_KhachThue> DangO()
        => _db.HopDong_KhachThues.Where(x => x.NgayRa == null && x.HopDong.TrangThai == TrangThaiHopDong.HieuLuc);

    private static string NoiGhiChu(string? cu, string them)
    {
        var s = string.IsNullOrWhiteSpace(cu) ? them : cu.Trim() + " | " + them;
        return s.Length <= 500 ? s : s[^500..];
    }

    /// <summary>Số lượng dịch vụ theo quy tắc: TheoPhong = 1, TheoNguoi = số người ở, TheoSoLuong = nhập tay.</summary>
    private static int TinhSoLuong(string cachTinh, int nhapTay, int soNguoi) => cachTinh switch
    {
        CachTinhDichVu.TheoPhong => 1,
        CachTinhDichVu.TheoNguoi => Math.Max(1, soNguoi),
        _ => Math.Max(1, nhapTay)
    };

    /// <summary>Cập nhật SoNguoiO = số người chưa ra và số lượng các dịch vụ TheoNguoi.</summary>
    private static void CapNhatSoNguoi(HopDong hd)
    {
        hd.SoNguoiO = hd.HopDong_KhachThues.Count(x => x.NgayRa == null);
        foreach (var dv in hd.HopDong_DichVus.Where(x => x.DichVu.CachTinh == CachTinhDichVu.TheoNguoi))
            dv.SoLuong = Math.Max(1, hd.SoNguoiO);
    }

    private async Task<string> SinhSoHopDongAsync()
    {
        var ds = await _db.HopDongs.Where(h => h.SoHopDong.StartsWith("HDTP-")).Select(h => h.SoHopDong).ToListAsync();
        var max = ds.Select(s => int.TryParse(s[5..], out var n) ? n : 0).DefaultIfEmpty(0).Max();
        return $"HDTP-{max + 1:000}";
    }

    // ===================== DANH SÁCH =====================

    public async Task<HopDongIndexVM> DanhSachAsync(string? trangThai, string? tuKhoa, int trang)
    {
        var homNay = DateTime.Today;
        var moc = homNay.AddDays(SoNgayCanhBaoHetHan);
        var q = _db.HopDongs.AsNoTracking().Include(h => h.Phong).Include(h => h.KhachDaiDien).AsQueryable();
        switch (trangThai)
        {
            case "SapHetHan":
                q = q.Where(h => h.TrangThai == TrangThaiHopDong.HieuLuc && h.NgayKetThuc >= homNay && h.NgayKetThuc <= moc); break;
            case "QuaHan":
                q = q.Where(h => h.TrangThai == TrangThaiHopDong.HieuLuc && h.NgayKetThuc < homNay); break;
            case null or "": break;
            default:
                q = q.Where(h => h.TrangThai == trangThai); break;
        }
        if (!string.IsNullOrWhiteSpace(tuKhoa))
        {
            var k = tuKhoa.Trim();
            q = q.Where(h => h.SoHopDong.Contains(k) || h.Phong.TenPhong.Contains(k)
                          || h.HopDong_KhachThues.Any(x => x.KhachThue.HoTen.Contains(k)));
        }
        q = q.OrderBy(h => h.TrangThai == TrangThaiHopDong.HieuLuc ? 0 : 1).ThenByDescending(h => h.NgayBatDau).ThenByDescending(h => h.MaHopDong);
        return new HopDongIndexVM { TrangThai = trangThai, TuKhoa = tuKhoa, Trang = await DanhSachTrang<HopDong>.TaoAsync(q, trang) };
    }

    // ===================== TẠO HỢP ĐỒNG =====================

    public async Task<HopDongTaoVM> ChuanBiTaoAsync(int? maPhong)
    {
        var homNay = DateTime.Today;
        var vm = new HopDongTaoVM
        {
            MaPhong = maPhong,
            NgayLap = homNay,
            NgayBatDau = homNay,
            NgayKetThuc = homNay.AddYears(1).AddDays(-1),
        };
        await NapDanhMucTaoAsync(vm);
        foreach (var d in vm.DichVus) d.Chon = d.CachTinh == CachTinhDichVu.TheoPhong;

        // Giá trị mặc định theo phòng: giá thuê = giá phòng, cọc = 1 tháng, chỉ số ban đầu = chỉ số mới nhất
        var p = vm.PhongTrongs.FirstOrDefault(x => x.MaPhong == maPhong);
        if (p != null)
        {
            vm.GiaThue = p.GiaThue;
            vm.TienCoc = p.GiaThue;
            vm.ChiSoDienBanDau = p.ChiSoDien;
            vm.ChiSoNuocBanDau = p.ChiSoNuoc;
        }
        else vm.MaPhong = null;
        return vm;
    }

    public async Task NapDanhMucTaoAsync(HopDongTaoVM vm)
    {
        vm.PhongTrongs = await _db.Phongs.AsNoTracking()
            .Where(p => p.TrangThai == TrangThaiPhong.Trong)
            .OrderBy(p => p.TenPhong)
            .Select(p => new PhongChonVM
            {
                MaPhong = p.MaPhong,
                TenPhong = p.TenPhong,
                TenLoaiPhong = p.LoaiPhong.TenLoaiPhong,
                GiaThue = p.GiaThue,
                SoNguoiToiDa = p.LoaiPhong.SoNguoiToiDa,
                ChiSoDien = p.ChiSoDienNuocs.OrderByDescending(c => c.Nam).ThenByDescending(c => c.Thang).Select(c => c.ChiSoDienMoi).FirstOrDefault(),
                ChiSoNuoc = p.ChiSoDienNuocs.OrderByDescending(c => c.Nam).ThenByDescending(c => c.Thang).Select(c => c.ChiSoNuocMoi).FirstOrDefault()
            }).ToListAsync();

        var dangO = DangO();
        vm.KhachRanhs = await _db.KhachThues.AsNoTracking()
            .Where(k => !dangO.Any(x => x.MaKhachThue == k.MaKhachThue))
            .OrderBy(k => k.HoTen).ToListAsync();

        vm.DichVus = await TaoDanhSachDichVuAsync(vm.DichVus.ToDictionary(d => d.MaDichVu));
    }

    /// <summary>Danh sách dịch vụ có thể đăng ký (không gồm điện, nước) + trạng thái đã chọn.</summary>
    private async Task<List<DichVuDangKyVM>> TaoDanhSachDichVuAsync(Dictionary<int, DichVuDangKyVM> daChon, ICollection<HopDong_DichVu>? daDangKy = null)
    {
        var dangKyIds = daDangKy?.Select(x => x.MaDichVu).ToHashSet() ?? new HashSet<int>();
        var dvs = await _db.DichVus.AsNoTracking()
            .Where(d => d.CachTinh != CachTinhDichVu.TheoChiSo && (d.DangApDung || dangKyIds.Contains(d.MaDichVu)))
            .OrderBy(d => d.MaDichVu).ToListAsync();
        return dvs.Select(d =>
        {
            var vm = new DichVuDangKyVM
            {
                MaDichVu = d.MaDichVu, TenDichVu = d.TenDichVu, CachTinh = d.CachTinh,
                DonViTinh = d.DonViTinh, DonGia = d.DonGia, DangApDung = d.DangApDung
            };
            if (daChon.TryGetValue(d.MaDichVu, out var c)) { vm.Chon = c.Chon; vm.SoLuong = Math.Max(1, c.SoLuong); }
            return vm;
        }).ToList();
    }

    public async Task<KetQua<int>> TaoAsync(HopDongTaoVM vm)
    {
        var phong = await _db.Phongs.Include(p => p.LoaiPhong).FirstOrDefaultAsync(p => p.MaPhong == vm.MaPhong);
        if (phong == null) return KetQua<int>.Loi("Phòng không tồn tại.", nameof(vm.MaPhong));
        if (phong.TrangThai != TrangThaiPhong.Trong)
            return KetQua<int>.Loi($"Phòng {phong.TenPhong} đang ở trạng thái \"{TrangThaiPhong.Nhan(phong.TrangThai)}\". Chỉ được lập hợp đồng cho phòng Trống.", nameof(vm.MaPhong));
        if (await _db.HopDongs.AnyAsync(h => h.MaPhong == phong.MaPhong && h.TrangThai == TrangThaiHopDong.HieuLuc))
            return KetQua<int>.Loi($"Phòng {phong.TenPhong} đã có hợp đồng hiệu lực.", nameof(vm.MaPhong));

        var batDau = vm.NgayBatDau!.Value.Date;
        var ketThuc = vm.NgayKetThuc!.Value.Date;
        if (ketThuc <= batDau) return KetQua<int>.Loi("Ngày kết thúc phải sau ngày bắt đầu.", nameof(vm.NgayKetThuc));
        if (vm.NgayLap!.Value.Date > batDau) return KetQua<int>.Loi("Ngày lập không được sau ngày bắt đầu.", nameof(vm.NgayLap));

        // Danh sách người ở: đại diện + người ở cùng (loại trùng)
        var daiDien = vm.MaKhachDaiDien!.Value;
        var dsNguoi = new List<int> { daiDien };
        dsNguoi.AddRange(vm.NguoiOCung.Where(x => x != daiDien).Distinct());
        if (dsNguoi.Count > phong.LoaiPhong.SoNguoiToiDa)
            return KetQua<int>.Loi($"Số người ở ({dsNguoi.Count}) vượt quá số người tối đa của loại phòng ({phong.LoaiPhong.SoNguoiToiDa}).", nameof(vm.NguoiOCung));
        if (await _db.KhachThues.CountAsync(k => dsNguoi.Contains(k.MaKhachThue)) != dsNguoi.Count)
            return KetQua<int>.Loi("Có khách thuê không tồn tại.", nameof(vm.NguoiOCung));

        // Một khách không được đồng thời ở trong 2 hợp đồng hiệu lực
        var banRoi = await DangO().Where(x => dsNguoi.Contains(x.MaKhachThue))
            .Select(x => x.KhachThue.HoTen + " (đang ở " + x.HopDong.Phong.TenPhong + ")").ToListAsync();
        if (banRoi.Count > 0)
            return KetQua<int>.Loi("Khách đang ở trong hợp đồng hiệu lực khác: " + string.Join(", ", banRoi) + ".");

        var tatCaDv = await _db.DichVus.ToDictionaryAsync(d => d.MaDichVu);
        var dvChon = new List<HopDong_DichVu>();
        foreach (var c in vm.DichVus.Where(d => d.Chon))
        {
            if (!tatCaDv.TryGetValue(c.MaDichVu, out var dv) || dv.CachTinh == CachTinhDichVu.TheoChiSo) continue;
            if (!dv.DangApDung) return KetQua<int>.Loi($"Dịch vụ \"{dv.TenDichVu}\" đã ngưng áp dụng.");
            dvChon.Add(new HopDong_DichVu { MaDichVu = dv.MaDichVu, SoLuong = TinhSoLuong(dv.CachTinh, c.SoLuong, dsNguoi.Count) });
        }

        // Lưu trong một transaction: HopDong + HopDong_KhachThue + HopDong_DichVu + Phong.TrangThai
        await using var tx = await _db.Database.BeginTransactionAsync();
        var hd = new HopDong
        {
            SoHopDong = await SinhSoHopDongAsync(),
            MaPhong = phong.MaPhong,
            MaKhachDaiDien = daiDien,
            NgayLap = vm.NgayLap.Value.Date,
            NgayBatDau = batDau,
            NgayKetThuc = ketThuc,
            GiaThue = vm.GiaThue!.Value,
            TienCoc = vm.TienCoc!.Value,
            SoNguoiO = dsNguoi.Count,
            ChiSoDienBanDau = vm.ChiSoDienBanDau!.Value,
            ChiSoNuocBanDau = vm.ChiSoNuocBanDau!.Value,
            TrangThai = TrangThaiHopDong.HieuLuc,
            GhiChu = string.IsNullOrWhiteSpace(vm.GhiChu) ? null : vm.GhiChu.Trim()
        };
        foreach (var ma in dsNguoi)
            hd.HopDong_KhachThues.Add(new HopDong_KhachThue { MaKhachThue = ma, LaNguoiDaiDien = ma == daiDien, NgayVao = batDau });
        foreach (var d in dvChon) hd.HopDong_DichVus.Add(d);
        _db.HopDongs.Add(hd);
        phong.TrangThai = TrangThaiPhong.DangThue;

        try
        {
            await _db.SaveChangesAsync();
            await tx.CommitAsync();
        }
        catch (DbUpdateException)
        {
            await tx.RollbackAsync();
            return KetQua<int>.Loi("Không lưu được hợp đồng (có thể phòng vừa được lập hợp đồng bởi người khác). Vui lòng thử lại.");
        }
        return KetQua<int>.Ok(hd.MaHopDong, $"Đã lập hợp đồng {hd.SoHopDong} cho phòng {phong.TenPhong}.");
    }

    // ===================== CHI TIẾT =====================

    public Task<HopDong?> LayDayDuAsync(int id)
        => _db.HopDongs.AsNoTracking()
            .Include(h => h.Phong).ThenInclude(p => p.LoaiPhong)
            .Include(h => h.KhachDaiDien)
            .Include(h => h.HopDong_KhachThues).ThenInclude(x => x.KhachThue)
            .Include(h => h.HopDong_DichVus).ThenInclude(x => x.DichVu)
            .AsSplitQuery()
            .FirstOrDefaultAsync(h => h.MaHopDong == id);

    public async Task<HopDongChiTietVM?> ChiTietAsync(int id)
    {
        var hd = await LayDayDuAsync(id);
        if (hd == null) return null;
        var hoaDons = await _db.HoaDons.AsNoTracking().Where(h => h.MaHopDong == id)
            .OrderByDescending(h => h.Nam).ThenByDescending(h => h.Thang).ToListAsync();
        var hieuLucHd = hoaDons.Where(h => h.TrangThai != TrangThaiHoaDon.DaHuy).ToList();
        var vm = new HopDongChiTietVM
        {
            HopDong = hd,
            NguoiO = hd.HopDong_KhachThues.OrderByDescending(x => x.LaNguoiDaiDien).ThenBy(x => x.NgayRa.HasValue).ThenBy(x => x.NgayVao).ToList(),
            HoaDons = hoaDons,
            TongPhaiThu = hieuLucHd.Sum(h => h.TongTien),
            TongDaThu = hieuLucHd.Sum(h => h.DaThanhToan),
            TongConNo = hieuLucHd.Sum(h => h.TongTien - h.DaThanhToan),
            SoNguoiDangO = hd.HopDong_KhachThues.Count(x => x.NgayRa == null),
            CoTheHuy = hd.TrangThai == TrangThaiHopDong.HieuLuc && hieuLucHd.Count == 0,
            TongTienDichVuThang = hd.HopDong_DichVus.Where(x => x.DichVu.DangApDung).Sum(x => x.SoLuong * x.DichVu.DonGia)
        };
        if (hd.TrangThai == TrangThaiHopDong.HieuLuc)
        {
            var dangO = DangO();
            var daTrongHd = hd.HopDong_KhachThues.Select(x => x.MaKhachThue).ToList();
            vm.KhachRanhs = await _db.KhachThues.AsNoTracking()
                .Where(k => !dangO.Any(x => x.MaKhachThue == k.MaKhachThue) && !daTrongHd.Contains(k.MaKhachThue))
                .OrderBy(k => k.HoTen).ToListAsync();
        }
        return vm;
    }

    // ===================== NGƯỜI Ở =====================

    private Task<HopDong?> LayDeSuaAsync(int id)
        => _db.HopDongs
            .Include(h => h.Phong).ThenInclude(p => p.LoaiPhong)
            .Include(h => h.HopDong_KhachThues)
            .Include(h => h.HopDong_DichVus).ThenInclude(x => x.DichVu)
            .AsSplitQuery()
            .FirstOrDefaultAsync(h => h.MaHopDong == id);

    public async Task<KetQua> ThemNguoiAsync(int maHopDong, int maKhachThue, DateTime? ngayVao)
    {
        var hd = await LayDeSuaAsync(maHopDong);
        if (hd == null) return KetQua.Loi("Không tìm thấy hợp đồng.");
        if (hd.TrangThai != TrangThaiHopDong.HieuLuc) return KetQua.Loi("Chỉ thêm người vào hợp đồng đang hiệu lực.");
        if (ngayVao == null) return KetQua.Loi("Vui lòng nhập ngày vào ở.");
        var ngay = ngayVao.Value.Date;
        if (ngay < hd.NgayBatDau || ngay > hd.NgayKetThuc)
            return KetQua.Loi($"Ngày vào phải trong thời hạn hợp đồng ({DinhDang.Ngay(hd.NgayBatDau)} – {DinhDang.Ngay(hd.NgayKetThuc)}).");

        var khach = await _db.KhachThues.FindAsync(maKhachThue);
        if (khach == null) return KetQua.Loi("Vui lòng chọn khách thuê.");
        var cu = hd.HopDong_KhachThues.FirstOrDefault(x => x.MaKhachThue == maKhachThue);
        if (cu != null)
            return KetQua.Loi(cu.NgayRa == null
                ? $"{khach.HoTen} đang ở trong hợp đồng này."
                : $"{khach.HoTen} đã từng ở trong hợp đồng này (ra ngày {DinhDang.Ngay(cu.NgayRa)}), không thể thêm lại.");
        if (await DangO().AnyAsync(x => x.MaKhachThue == maKhachThue))
            return KetQua.Loi($"{khach.HoTen} đang ở trong một hợp đồng hiệu lực khác.");

        var soDangO = hd.HopDong_KhachThues.Count(x => x.NgayRa == null);
        if (soDangO + 1 > hd.Phong.LoaiPhong.SoNguoiToiDa)
            return KetQua.Loi($"Phòng {hd.Phong.TenPhong} tối đa {hd.Phong.LoaiPhong.SoNguoiToiDa} người, hiện đã có {soDangO} người.");

        await using var tx = await _db.Database.BeginTransactionAsync();
        hd.HopDong_KhachThues.Add(new HopDong_KhachThue { MaHopDong = hd.MaHopDong, MaKhachThue = maKhachThue, LaNguoiDaiDien = false, NgayVao = ngay });
        CapNhatSoNguoi(hd);
        await _db.SaveChangesAsync();
        await tx.CommitAsync();
        return KetQua.Ok($"Đã thêm {khach.HoTen} vào ở. Số người ở hiện tại: {hd.SoNguoiO}.");
    }

    public async Task<KetQua> GhiNgayRaAsync(int maHopDong, int maKhachThue, DateTime? ngayRa)
    {
        var hd = await LayDeSuaAsync(maHopDong);
        if (hd == null) return KetQua.Loi("Không tìm thấy hợp đồng.");
        if (hd.TrangThai != TrangThaiHopDong.HieuLuc) return KetQua.Loi("Chỉ ghi ngày ra cho hợp đồng đang hiệu lực.");
        var dong = hd.HopDong_KhachThues.FirstOrDefault(x => x.MaKhachThue == maKhachThue);
        if (dong == null) return KetQua.Loi("Khách không có trong hợp đồng.");
        if (dong.LaNguoiDaiDien) return KetQua.Loi("Không thể ghi ngày ra cho người đại diện. Hãy kết thúc hợp đồng nếu người đại diện trả phòng.");
        if (dong.NgayRa != null) return KetQua.Loi("Khách này đã có ngày ra.");
        if (ngayRa == null) return KetQua.Loi("Vui lòng nhập ngày ra.");
        var ngay = ngayRa.Value.Date;
        if (ngay < dong.NgayVao) return KetQua.Loi($"Ngày ra không được trước ngày vào ({DinhDang.Ngay(dong.NgayVao)}).");
        if (ngay > DateTime.Today) return KetQua.Loi("Ngày ra không được ở tương lai.");

        await using var tx = await _db.Database.BeginTransactionAsync();
        dong.NgayRa = ngay;
        CapNhatSoNguoi(hd);
        await _db.SaveChangesAsync();
        await tx.CommitAsync();
        return KetQua.Ok($"Đã ghi ngày ra {DinhDang.Ngay(ngay)}. Số người ở còn lại: {hd.SoNguoiO}.");
    }

    // ===================== DỊCH VỤ ĐĂNG KÝ =====================

    public async Task<HopDongDichVuVM?> LayDichVuAsync(int id)
    {
        var hd = await LayDayDuAsync(id);
        if (hd == null) return null;
        var daChon = hd.HopDong_DichVus.ToDictionary(x => x.MaDichVu, x => new DichVuDangKyVM { MaDichVu = x.MaDichVu, Chon = true, SoLuong = x.SoLuong });
        return new HopDongDichVuVM
        {
            MaHopDong = hd.MaHopDong, SoHopDong = hd.SoHopDong, TenPhong = hd.Phong.TenPhong, SoNguoiO = hd.SoNguoiO,
            DichVus = await TaoDanhSachDichVuAsync(daChon, hd.HopDong_DichVus)
        };
    }

    public async Task<KetQua> CapNhatDichVuAsync(HopDongDichVuVM vm)
    {
        var hd = await LayDeSuaAsync(vm.MaHopDong);
        if (hd == null) return KetQua.Loi("Không tìm thấy hợp đồng.");
        if (hd.TrangThai != TrangThaiHopDong.HieuLuc) return KetQua.Loi("Chỉ sửa dịch vụ của hợp đồng đang hiệu lực.");
        var tatCa = await _db.DichVus.ToDictionaryAsync(d => d.MaDichVu);

        await using var tx = await _db.Database.BeginTransactionAsync();
        foreach (var c in vm.DichVus)
        {
            if (!tatCa.TryGetValue(c.MaDichVu, out var dv) || dv.CachTinh == CachTinhDichVu.TheoChiSo) continue;
            var cu = hd.HopDong_DichVus.FirstOrDefault(x => x.MaDichVu == c.MaDichVu);
            if (c.Chon)
            {
                if (cu == null && !dv.DangApDung) return KetQua.Loi($"Dịch vụ \"{dv.TenDichVu}\" đã ngưng áp dụng, không thể đăng ký mới.");
                var sl = TinhSoLuong(dv.CachTinh, c.SoLuong, hd.SoNguoiO);
                if (cu == null) hd.HopDong_DichVus.Add(new HopDong_DichVu { MaHopDong = hd.MaHopDong, MaDichVu = dv.MaDichVu, SoLuong = sl });
                else cu.SoLuong = sl;
            }
            else if (cu != null)
            {
                _db.HopDong_DichVus.Remove(cu);
            }
        }
        await _db.SaveChangesAsync();
        await tx.CommitAsync();
        return KetQua.Ok("Đã cập nhật dịch vụ đăng ký. Thay đổi áp dụng cho các hóa đơn lập sau.");
    }

    // ===================== GIA HẠN =====================

    public async Task<GiaHanVM?> ChuanBiGiaHanAsync(int id)
    {
        var hd = await _db.HopDongs.AsNoTracking().Include(h => h.Phong).FirstOrDefaultAsync(h => h.MaHopDong == id);
        if (hd == null) return null;
        return new GiaHanVM
        {
            MaHopDong = hd.MaHopDong, SoHopDong = hd.SoHopDong, TenPhong = hd.Phong.TenPhong,
            NgayKetThucCu = hd.NgayKetThuc, GiaThueCu = hd.GiaThue,
            NgayKetThucMoi = hd.NgayKetThuc.AddYears(1), GiaThueMoi = hd.GiaThue
        };
    }

    public async Task<KetQua> GiaHanAsync(GiaHanVM vm, string nguoi)
    {
        var hd = await _db.HopDongs.FindAsync(vm.MaHopDong);
        if (hd == null) return KetQua.Loi("Không tìm thấy hợp đồng.");
        if (hd.TrangThai != TrangThaiHopDong.HieuLuc) return KetQua.Loi("Chỉ gia hạn hợp đồng đang hiệu lực.");
        var moi = vm.NgayKetThucMoi!.Value.Date;
        if (moi <= hd.NgayKetThuc)
            return KetQua.Loi($"Ngày kết thúc mới phải sau ngày kết thúc cũ ({DinhDang.Ngay(hd.NgayKetThuc)}).", nameof(vm.NgayKetThucMoi));

        var ghiChu = $"Gia hạn ngày {DinhDang.Ngay(DateTime.Today)} ({nguoi}): {DinhDang.Ngay(hd.NgayKetThuc)} → {DinhDang.Ngay(moi)}";
        if (vm.GiaThueMoi!.Value != hd.GiaThue) ghiChu += $", giá thuê {DinhDang.So(hd.GiaThue)} → {DinhDang.So(vm.GiaThueMoi.Value)}";
        if (!string.IsNullOrWhiteSpace(vm.GhiChu)) ghiChu += $". {vm.GhiChu.Trim()}";

        hd.NgayKetThuc = moi;
        hd.GiaThue = vm.GiaThueMoi.Value;   // áp dụng cho các hóa đơn lập sau
        hd.GhiChu = NoiGhiChu(hd.GhiChu, ghiChu);
        await _db.SaveChangesAsync();
        return KetQua.Ok($"Đã gia hạn hợp đồng {hd.SoHopDong} đến {DinhDang.Ngay(moi)}.");
    }

    // ===================== KẾT THÚC / TRẢ PHÒNG =====================

    public async Task<KetThucVM?> ChuanBiKetThucAsync(int id, DateTime? ngayTra)
    {
        var hd = await _db.HopDongs.AsNoTracking().Include(h => h.Phong).Include(h => h.KhachDaiDien).FirstOrDefaultAsync(h => h.MaHopDong == id);
        if (hd == null) return null;
        var ngay = (ngayTra ?? DateTime.Today).Date;
        var vm = new KetThucVM
        {
            MaHopDong = hd.MaHopDong, SoHopDong = hd.SoHopDong, TenPhong = hd.Phong.TenPhong,
            NguoiDaiDien = hd.KhachDaiDien.HoTen, NgayBatDau = hd.NgayBatDau, NgayKetThuc = hd.NgayKetThuc,
            NgayTraPhong = ngay, TienCoc = hd.TienCoc
        };
        await TinhCongNoVaCanhBaoAsync(hd, vm, ngay);
        return vm;
    }

    private async Task TinhCongNoVaCanhBaoAsync(HopDong hd, KetThucVM vm, DateTime ngay)
    {
        vm.HoaDonNo = await _db.HoaDons.AsNoTracking()
            .Where(h => h.MaHopDong == hd.MaHopDong && (h.TrangThai == TrangThaiHoaDon.ChuaThanhToan || h.TrangThai == TrangThaiHoaDon.ThanhToanMotPhan))
            .OrderBy(h => h.Nam).ThenBy(h => h.Thang).ToListAsync();
        vm.CongNo = vm.HoaDonNo.Sum(h => h.TongTien - h.DaThanhToan);

        // Kiểm tra kỳ cuối (tháng trả phòng) và kỳ liền trước: đã có chỉ số và hóa đơn chưa?
        var kyCuoi = Ky.SoKy(ngay.Month, ngay.Year);
        var kyDau = Ky.SoKy(hd.NgayBatDau.Month, hd.NgayBatDau.Year);
        for (var k = Math.Max(kyDau, kyCuoi - 1); k <= kyCuoi; k++)
        {
            int nam = (k - 1) / 12, thang = (k - 1) % 12 + 1;
            var coChiSo = await _db.ChiSoDienNuocs.AnyAsync(c => c.MaPhong == hd.MaPhong && c.Thang == thang && c.Nam == nam);
            var coHoaDon = await _db.HoaDons.AnyAsync(h => h.MaHopDong == hd.MaHopDong && h.Thang == thang && h.Nam == nam && h.TrangThai != TrangThaiHoaDon.DaHuy);
            var ky = DinhDang.Ky(thang, nam);
            if (!coChiSo)
                vm.CanhBaos.Add(new CanhBaoVM { NoiDung = $"Kỳ {ky} chưa ghi chỉ số điện nước.", Link = $"/ChiSo?thang={thang}&nam={nam}", NhanLink = "Ghi chỉ số" });
            if (!coHoaDon)
                vm.CanhBaos.Add(new CanhBaoVM { NoiDung = $"Kỳ {ky} chưa lập hóa đơn.", Link = $"/HoaDon/Tao?maHopDong={hd.MaHopDong}&thang={thang}&nam={nam}", NhanLink = "Lập hóa đơn" });
        }
    }

    public async Task<KetQua> KetThucAsync(KetThucVM vm, string nguoi)
    {
        var hd = await _db.HopDongs.Include(h => h.Phong).Include(h => h.HopDong_KhachThues).FirstOrDefaultAsync(h => h.MaHopDong == vm.MaHopDong);
        if (hd == null) return KetQua.Loi("Không tìm thấy hợp đồng.");
        if (hd.TrangThai != TrangThaiHopDong.HieuLuc) return KetQua.Loi("Hợp đồng không còn hiệu lực.");
        var ngay = vm.NgayTraPhong!.Value.Date;
        if (ngay < hd.NgayBatDau) return KetQua.Loi($"Ngày trả phòng không được trước ngày bắt đầu ({DinhDang.Ngay(hd.NgayBatDau)}).", nameof(vm.NgayTraPhong));
        if (ngay > DateTime.Today) return KetQua.Loi("Ngày trả phòng không được ở tương lai.", nameof(vm.NgayTraPhong));

        var congNo = await _db.HoaDons
            .Where(h => h.MaHopDong == hd.MaHopDong && (h.TrangThai == TrangThaiHoaDon.ChuaThanhToan || h.TrangThai == TrangThaiHoaDon.ThanhToanMotPhan))
            .SumAsync(h => (decimal?)(h.TongTien - h.DaThanhToan)) ?? 0;
        var hoanCoc = hd.TienCoc - congNo;
        var ketQuaCoc = hoanCoc >= 0
            ? $"hoàn cọc dự kiến {DinhDang.So(hoanCoc)}đ"
            : $"khách cần trả thêm {DinhDang.So(-hoanCoc)}đ";
        var ghiChu = $"Trả phòng ngày {DinhDang.Ngay(ngay)} ({nguoi}): công nợ {DinhDang.So(congNo)}đ, tiền cọc {DinhDang.So(hd.TienCoc)}đ, {ketQuaCoc}";
        if (!string.IsNullOrWhiteSpace(vm.GhiChu)) ghiChu += $". {vm.GhiChu.Trim()}";

        await using var tx = await _db.Database.BeginTransactionAsync();
        hd.TrangThai = TrangThaiHopDong.DaKetThuc;
        hd.NgayTraPhong = ngay;
        hd.GhiChu = NoiGhiChu(hd.GhiChu, ghiChu);
        foreach (var x in hd.HopDong_KhachThues.Where(x => x.NgayRa == null))
            x.NgayRa = ngay < x.NgayVao ? x.NgayVao : ngay;
        if (hd.Phong.TrangThai == TrangThaiPhong.DangThue) hd.Phong.TrangThai = TrangThaiPhong.Trong;
        await _db.SaveChangesAsync();
        await tx.CommitAsync();
        return KetQua.Ok($"Đã kết thúc hợp đồng {hd.SoHopDong}, phòng {hd.Phong.TenPhong} chuyển về Trống. Tiền cọc {DinhDang.Tien(hd.TienCoc)} − công nợ {DinhDang.Tien(congNo)} → {ketQuaCoc}.");
    }

    // ===================== HỦY (Admin) =====================

    public async Task<KetQua> HuyAsync(int id, string nguoi)
    {
        var hd = await _db.HopDongs.Include(h => h.Phong).Include(h => h.HopDong_KhachThues).FirstOrDefaultAsync(h => h.MaHopDong == id);
        if (hd == null) return KetQua.Loi("Không tìm thấy hợp đồng.");
        if (hd.TrangThai != TrangThaiHopDong.HieuLuc) return KetQua.Loi("Chỉ hủy được hợp đồng đang hiệu lực.");
        if (await _db.HoaDons.AnyAsync(h => h.MaHopDong == id && h.TrangThai != TrangThaiHoaDon.DaHuy))
            return KetQua.Loi("Hợp đồng đã có hóa đơn nên không thể hủy. Hãy dùng chức năng Kết thúc hợp đồng.");

        await using var tx = await _db.Database.BeginTransactionAsync();
        var homNay = DateTime.Today;
        hd.TrangThai = TrangThaiHopDong.DaHuy;
        hd.GhiChu = NoiGhiChu(hd.GhiChu, $"Hủy hợp đồng ngày {DinhDang.Ngay(homNay)} ({nguoi})");
        foreach (var x in hd.HopDong_KhachThues.Where(x => x.NgayRa == null))
            x.NgayRa = homNay < x.NgayVao ? x.NgayVao : homNay;
        if (hd.Phong.TrangThai == TrangThaiPhong.DangThue) hd.Phong.TrangThai = TrangThaiPhong.Trong;
        await _db.SaveChangesAsync();
        await tx.CommitAsync();
        return KetQua.Ok($"Đã hủy hợp đồng {hd.SoHopDong}. Phòng {hd.Phong.TenPhong} trở về Trống.");
    }
}
