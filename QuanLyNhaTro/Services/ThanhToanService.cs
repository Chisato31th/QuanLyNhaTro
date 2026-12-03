using Microsoft.EntityFrameworkCore;
using QuanLyNhaTro.Data;
using QuanLyNhaTro.Helpers;
using QuanLyNhaTro.Models.Entities;
using QuanLyNhaTro.Models.ViewModels;

namespace QuanLyNhaTro.Services;

/// <summary>Ghi nhận thanh toán, xóa phiếu thu, công nợ và lịch sử thanh toán.</summary>
public interface IThanhToanService
{
    Task<HoaDon?> LayHoaDonAsync(int maHoaDon);
    Task<KetQua> GhiNhanAsync(ThanhToanFormVM vm, string nguoiThu);
    Task<KetQua<int>> XoaAsync(int maThanhToan);
    Task<ThanhToanIndexVM> DanhSachAsync(ThanhToanLocVM loc);
    Task<List<ThanhToan>> TatCaTheoLocAsync(ThanhToanLocVM loc);
    Task<CongNoIndexVM> CongNoAsync(int? maPhong, bool chiQuaHan, int trang);
    Task<List<vw_CongNo>> TatCaCongNoAsync(int? maPhong, bool chiQuaHan);
}

public class ThanhToanService : IThanhToanService
{
    private readonly QuanLyNhaTroContext _db;
    public ThanhToanService(QuanLyNhaTroContext db) => _db = db;

    public Task<HoaDon?> LayHoaDonAsync(int maHoaDon)
        => _db.HoaDons.AsNoTracking().Include(h => h.Phong).Include(h => h.HopDong).ThenInclude(x => x.KhachDaiDien)
            .FirstOrDefaultAsync(h => h.MaHoaDon == maHoaDon);

    /// <summary>Cập nhật DaThanhToan = tổng các lần thu và trạng thái hóa đơn.</summary>
    private static void TinhLai(HoaDon h)
    {
        h.DaThanhToan = h.ThanhToans.Sum(t => t.SoTien);
        h.TrangThai = TrangThaiHoaDon.TinhTrangThai(h.TongTien, h.DaThanhToan);
    }

    public async Task<KetQua> GhiNhanAsync(ThanhToanFormVM vm, string nguoiThu)
    {
        var h = await _db.HoaDons.Include(x => x.ThanhToans).FirstOrDefaultAsync(x => x.MaHoaDon == vm.MaHoaDon);
        if (h == null) return KetQua.Loi("Không tìm thấy hóa đơn.");
        if (h.TrangThai == TrangThaiHoaDon.DaHuy) return KetQua.Loi("Hóa đơn đã hủy, không thể thu tiền.");
        var conNo = h.TongTien - h.DaThanhToan;
        if (conNo <= 0) return KetQua.Loi("Hóa đơn đã thanh toán đủ.");
        var soTien = vm.SoTien!.Value;
        if (soTien <= 0) return KetQua.Loi("Số tiền phải lớn hơn 0.", nameof(vm.SoTien));
        if (soTien > conNo) return KetQua.Loi($"Số tiền không được vượt quá số còn nợ ({DinhDang.Tien(conNo)}).", nameof(vm.SoTien));
        var ngay = vm.NgayThanhToan!.Value.Date;
        if (ngay > DateTime.Today) return KetQua.Loi("Ngày thanh toán không được sau hôm nay.", nameof(vm.NgayThanhToan));
        if (!PhuongThucThanhToan.TatCa.Contains(vm.PhuongThuc)) return KetQua.Loi("Phương thức thanh toán không hợp lệ.", nameof(vm.PhuongThuc));

        await using var tx = await _db.Database.BeginTransactionAsync();
        h.ThanhToans.Add(new ThanhToan
        {
            MaHoaDon = h.MaHoaDon, NgayThanhToan = ngay, SoTien = soTien, PhuongThuc = vm.PhuongThuc,
            NguoiThu = nguoiThu, GhiChu = string.IsNullOrWhiteSpace(vm.GhiChu) ? null : vm.GhiChu.Trim()
        });
        TinhLai(h);
        await _db.SaveChangesAsync();
        await tx.CommitAsync();
        return KetQua.Ok($"Đã thu {DinhDang.Tien(soTien)} cho hóa đơn {h.SoHoaDon}. " +
                         (h.TrangThai == TrangThaiHoaDon.DaThanhToan ? "Hóa đơn đã thanh toán đủ." : $"Còn nợ {DinhDang.Tien(h.TongTien - h.DaThanhToan)}."));
    }

    public async Task<KetQua<int>> XoaAsync(int maThanhToan)
    {
        var t = await _db.ThanhToans.FirstOrDefaultAsync(x => x.MaThanhToan == maThanhToan);
        if (t == null) return KetQua<int>.Loi("Không tìm thấy phiếu thu.");
        var h = await _db.HoaDons.Include(x => x.ThanhToans).FirstAsync(x => x.MaHoaDon == t.MaHoaDon);
        if (h.TrangThai == TrangThaiHoaDon.DaHuy) return KetQua<int>.Loi("Hóa đơn đã hủy.");

        await using var tx = await _db.Database.BeginTransactionAsync();
        h.ThanhToans.Remove(t);
        _db.ThanhToans.Remove(t);
        TinhLai(h);   // tính lại số đã thu và trạng thái
        await _db.SaveChangesAsync();
        await tx.CommitAsync();
        return KetQua<int>.Ok(h.MaHoaDon, $"Đã xóa phiếu thu {DinhDang.Tien(t.SoTien)} ngày {DinhDang.Ngay(t.NgayThanhToan)}. Hóa đơn {h.SoHoaDon}: đã thu {DinhDang.Tien(h.DaThanhToan)} – {TrangThaiHoaDon.Nhan(h.TrangThai)}.");
    }

    private IQueryable<ThanhToan> Loc(ThanhToanLocVM loc)
    {
        var q = _db.ThanhToans.AsNoTracking().AsQueryable();
        if (loc.TuNgay.HasValue) q = q.Where(t => t.NgayThanhToan >= loc.TuNgay.Value.Date);
        if (loc.DenNgay.HasValue) q = q.Where(t => t.NgayThanhToan <= loc.DenNgay.Value.Date);
        if (!string.IsNullOrEmpty(loc.PhuongThuc)) q = q.Where(t => t.PhuongThuc == loc.PhuongThuc);
        return q;
    }

    public async Task<ThanhToanIndexVM> DanhSachAsync(ThanhToanLocVM loc)
    {
        var q = Loc(loc);
        return new ThanhToanIndexVM
        {
            Loc = loc,
            TongDaThu = await q.SumAsync(t => (decimal?)t.SoTien) ?? 0,
            TongTienMat = await q.Where(t => t.PhuongThuc == PhuongThucThanhToan.TienMat).SumAsync(t => (decimal?)t.SoTien) ?? 0,
            TongChuyenKhoan = await q.Where(t => t.PhuongThuc == PhuongThucThanhToan.ChuyenKhoan).SumAsync(t => (decimal?)t.SoTien) ?? 0,
            SoPhieu = await q.CountAsync(),
            Trang = await DanhSachTrang<ThanhToan>.TaoAsync(
                q.Include(t => t.HoaDon).ThenInclude(h => h.Phong)
                 .Include(t => t.HoaDon).ThenInclude(h => h.HopDong).ThenInclude(x => x.KhachDaiDien)
                 .OrderByDescending(t => t.NgayThanhToan).ThenByDescending(t => t.MaThanhToan), loc.Trang)
        };
    }

    public Task<List<ThanhToan>> TatCaTheoLocAsync(ThanhToanLocVM loc)
        => Loc(loc).Include(t => t.HoaDon).ThenInclude(h => h.Phong)
            .Include(t => t.HoaDon).ThenInclude(h => h.HopDong).ThenInclude(x => x.KhachDaiDien)
            .OrderByDescending(t => t.NgayThanhToan).ToListAsync();

    private IQueryable<vw_CongNo> LocCongNo(int? maPhong, bool chiQuaHan)
    {
        var q = _db.vw_CongNos.AsNoTracking().AsQueryable();
        if (maPhong.HasValue) q = q.Where(x => x.MaPhong == maPhong);
        if (chiQuaHan) q = q.Where(x => x.SoNgayQuaHan > 0);
        return q;
    }

    public async Task<CongNoIndexVM> CongNoAsync(int? maPhong, bool chiQuaHan, int trang)
    {
        var tatCa = await LocCongNo(maPhong, chiQuaHan).OrderByDescending(x => x.SoNgayQuaHan).ThenBy(x => x.TenPhong).ToListAsync();
        return new CongNoIndexVM
        {
            MaPhong = maPhong, ChiQuaHan = chiQuaHan,
            Phongs = await _db.Phongs.AsNoTracking().OrderBy(p => p.TenPhong).ToListAsync(),
            TongNo = tatCa.Sum(x => x.ConNo),
            SoHoaDon = tatCa.Count,
            SoQuaHan = tatCa.Count(x => x.SoNgayQuaHan > 0),
            TongNoQuaHan = tatCa.Where(x => x.SoNgayQuaHan > 0).Sum(x => x.ConNo),
            GopTheoPhong = tatCa.GroupBy(x => new { x.MaPhong, x.TenPhong, x.MaKhachThue, x.NguoiDaiDien, x.SoDienThoai })
                .Select(g => new CongNoGopVM
                {
                    MaPhong = g.Key.MaPhong, TenPhong = g.Key.TenPhong, MaKhachThue = g.Key.MaKhachThue,
                    NguoiDaiDien = g.Key.NguoiDaiDien, SoDienThoai = g.Key.SoDienThoai,
                    SoHoaDon = g.Count(), TongNo = g.Sum(x => x.ConNo), SoNgayQuaHanLonNhat = g.Max(x => x.SoNgayQuaHan)
                }).OrderByDescending(x => x.TongNo).ToList(),
            Trang = DanhSachTrang<vw_CongNo>.Tao(tatCa, trang)
        };
    }

    public Task<List<vw_CongNo>> TatCaCongNoAsync(int? maPhong, bool chiQuaHan)
        => LocCongNo(maPhong, chiQuaHan).OrderBy(x => x.TenPhong).ThenBy(x => x.Nam).ThenBy(x => x.Thang).ToListAsync();
}
