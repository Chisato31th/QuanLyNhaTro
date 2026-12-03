using Microsoft.EntityFrameworkCore;
using QuanLyNhaTro.Data;
using QuanLyNhaTro.Helpers;
using QuanLyNhaTro.Models.Entities;
using QuanLyNhaTro.Models.ViewModels;

namespace QuanLyNhaTro.Services;

/// <summary>Dashboard, thống kê phòng trống, doanh thu và tra cứu lịch sử thuê.</summary>
public interface IThongKeService
{
    Task<DashboardVM> DashboardAsync();
    Task<ThongKePhongVM> PhongAsync();
    Task<ThongKeDoanhThuVM> DoanhThuAsync(int nam);
    Task<List<TraCuuKhachVM>> TraCuuKhachAsync(string tuKhoa, DateTime? tuNgay, DateTime? denNgay);
    Task<TraCuuPhongVM?> TraCuuPhongAsync(int maPhong, DateTime? tuNgay, DateTime? denNgay);
    Task<List<Phong>> DanhSachPhongAsync();
}

public class ThongKeService : IThongKeService
{
    private readonly QuanLyNhaTroContext _db;
    public ThongKeService(QuanLyNhaTroContext db) => _db = db;

    public Task<List<Phong>> DanhSachPhongAsync() => _db.Phongs.AsNoTracking().OrderBy(p => p.TenPhong).ToListAsync();

    // ===================== DASHBOARD =====================

    public async Task<DashboardVM> DashboardAsync()
    {
        var homNay = DateTime.Today;
        var vm = new DashboardVM();

        var dem = await _db.Phongs.AsNoTracking().GroupBy(p => p.TrangThai).Select(g => new { g.Key, SoLuong = g.Count() }).ToListAsync();
        vm.TongPhong = dem.Sum(x => x.SoLuong);
        vm.DangThue = dem.FirstOrDefault(x => x.Key == TrangThaiPhong.DangThue)?.SoLuong ?? 0;
        vm.Trong = dem.FirstOrDefault(x => x.Key == TrangThaiPhong.Trong)?.SoLuong ?? 0;
        vm.BaoTri = dem.FirstOrDefault(x => x.Key == TrangThaiPhong.BaoTri)?.SoLuong ?? 0;

        // Thực thu tháng này = tổng tiền thu theo ngày thanh toán
        var dauThang = new DateTime(homNay.Year, homNay.Month, 1);
        vm.ThucThuThangNay = await _db.ThanhToans.Where(t => t.NgayThanhToan >= dauThang && t.NgayThanhToan <= homNay)
            .SumAsync(t => (decimal?)t.SoTien) ?? 0;

        var congNo = await _db.vw_CongNos.AsNoTracking().ToListAsync();
        vm.TongCongNo = congNo.Sum(x => x.ConNo);
        vm.SoHoaDonNo = congNo.Count;
        vm.SoHoaDonQuaHan = congNo.Count(x => x.SoNgayQuaHan > 0);
        vm.Top5No = congNo.GroupBy(x => new { x.MaPhong, x.TenPhong, x.MaKhachThue, x.NguoiDaiDien, x.SoDienThoai })
            .Select(g => new CongNoGopVM
            {
                MaPhong = g.Key.MaPhong, TenPhong = g.Key.TenPhong, MaKhachThue = g.Key.MaKhachThue, NguoiDaiDien = g.Key.NguoiDaiDien,
                SoDienThoai = g.Key.SoDienThoai, SoHoaDon = g.Count(), TongNo = g.Sum(x => x.ConNo), SoNgayQuaHanLonNhat = g.Max(x => x.SoNgayQuaHan)
            }).OrderByDescending(x => x.TongNo).Take(5).ToList();

        // Hợp đồng sắp hết hạn trong 30 ngày (kèm hợp đồng đã quá hạn mà vẫn hiệu lực)
        var moc = homNay.AddDays(HopDongService.SoNgayCanhBaoHetHan);
        vm.HopDongSapHetHan = await _db.HopDongs.AsNoTracking().Include(h => h.Phong).Include(h => h.KhachDaiDien)
            .Where(h => h.TrangThai == TrangThaiHopDong.HieuLuc && h.NgayKetThuc <= moc)
            .OrderBy(h => h.NgayKetThuc).ToListAsync();

        // Phòng chưa ghi chỉ số kỳ trước
        (vm.ThangKyTruoc, vm.NamKyTruoc) = Ky.KyTruoc(homNay);
        int t = vm.ThangKyTruoc, n = vm.NamKyTruoc;
        vm.PhongChuaGhiChiSo = (await _db.HopDongs.AsNoTracking().Include(h => h.Phong).Include(h => h.KhachDaiDien)
                .HieuLucTrongKy(t, n)
                .Where(h => !_db.ChiSoDienNuocs.Any(c => c.MaPhong == h.MaPhong && c.Thang == t && c.Nam == n))
                .ToListAsync())
            .GroupBy(h => h.MaPhong).Select(g => g.OrderByDescending(h => h.NgayBatDau).First())
            .OrderBy(h => h.Phong.TenPhong).ToList();

        // Thực thu 6 tháng gần nhất (biểu đồ nhỏ)
        var tu = dauThang.AddMonths(-5);
        var thu = await _db.ThanhToans.Where(x => x.NgayThanhToan >= tu && x.NgayThanhToan <= homNay)
            .GroupBy(x => new { x.NgayThanhToan.Year, x.NgayThanhToan.Month })
            .Select(g => new { g.Key.Year, g.Key.Month, Tong = g.Sum(x => x.SoTien) }).ToListAsync();
        for (var d = tu; d <= dauThang; d = d.AddMonths(1))
        {
            vm.NhanThucThu6Thang.Add(DinhDang.Ky(d.Month, d.Year));
            vm.ThucThu6Thang.Add(thu.FirstOrDefault(x => x.Year == d.Year && x.Month == d.Month)?.Tong ?? 0);
        }
        return vm;
    }

    // ===================== PHÒNG TRỐNG & LẤP ĐẦY =====================

    public async Task<ThongKePhongVM> PhongAsync()
    {
        var homNay = DateTime.Today;
        var phongs = await _db.Phongs.AsNoTracking().Include(p => p.LoaiPhong).OrderBy(p => p.TenPhong).ToListAsync();
        // Ngày trả phòng gần nhất của từng phòng (hợp đồng đã kết thúc)
        var traGanNhat = await _db.HopDongs.AsNoTracking()
            .Where(h => h.TrangThai == TrangThaiHopDong.DaKetThuc && h.NgayTraPhong != null)
            .GroupBy(h => h.MaPhong).Select(g => new { MaPhong = g.Key, Ngay = g.Max(h => h.NgayTraPhong) }).ToListAsync();

        return new ThongKePhongVM
        {
            TongPhong = phongs.Count,
            DangThue = phongs.Count(p => p.TrangThai == TrangThaiPhong.DangThue),
            Trong = phongs.Count(p => p.TrangThai == TrangThaiPhong.Trong),
            BaoTri = phongs.Count(p => p.TrangThai == TrangThaiPhong.BaoTri),
            PhongTrongs = phongs.Where(p => p.TrangThai == TrangThaiPhong.Trong).Select(p =>
            {
                var ngay = traGanNhat.FirstOrDefault(x => x.MaPhong == p.MaPhong)?.Ngay;
                return new PhongTrongDongVM { Phong = p, NgayTraPhongGanNhat = ngay, SoNgayTrong = ngay.HasValue ? (homNay - ngay.Value).Days : null };
            }).OrderByDescending(x => x.SoNgayTrong ?? int.MaxValue).ToList(),
            TheoTang = phongs.GroupBy(p => p.Tang).OrderBy(g => g.Key).Select(g => new LapDayTangVM
            {
                Tang = g.Key, TongPhong = g.Count(),
                DangThue = g.Count(p => p.TrangThai == TrangThaiPhong.DangThue),
                Trong = g.Count(p => p.TrangThai == TrangThaiPhong.Trong),
                BaoTri = g.Count(p => p.TrangThai == TrangThaiPhong.BaoTri)
            }).ToList()
        };
    }

    // ===================== DOANH THU =====================

    public async Task<ThongKeDoanhThuVM> DoanhThuAsync(int nam)
    {
        // "Phát sinh theo kỳ hóa đơn" – từ view vw_DoanhThuThang
        var phatSinh = await _db.vw_DoanhThuThangs.AsNoTracking().Where(x => x.Nam == nam).ToListAsync();
        // "Thực thu theo ngày thanh toán" – từ bảng ThanhToan
        var thucThu = await _db.ThanhToans.AsNoTracking().Where(t => t.NgayThanhToan.Year == nam)
            .GroupBy(t => t.NgayThanhToan.Month).Select(g => new { Thang = g.Key, Tong = g.Sum(t => t.SoTien) }).ToListAsync();

        var namHd = await _db.HoaDons.Select(h => h.Nam).Distinct().ToListAsync();
        var namTt = await _db.ThanhToans.Select(t => t.NgayThanhToan.Year).Distinct().ToListAsync();
        var cacNam = namHd.Union(namTt).Append(DateTime.Today.Year).Append(nam).Distinct().OrderByDescending(x => x).ToList();

        var vm = new ThongKeDoanhThuVM { Nam = nam, CacNam = cacNam };
        for (int t = 1; t <= 12; t++)
        {
            var p = phatSinh.FirstOrDefault(x => x.Thang == t);
            vm.Thangs.Add(new DoanhThuThangVM
            {
                Thang = t,
                SoHoaDon = p?.SoHoaDon ?? 0,
                TienPhong = p?.TienPhong ?? 0, TienDien = p?.TienDien ?? 0, TienNuoc = p?.TienNuoc ?? 0, TienDichVu = p?.TienDichVu ?? 0,
                GiamTru = p?.GiamTru ?? 0, PhaiThu = p?.TongPhaiThu ?? 0, DaThu = p?.DaThu ?? 0, ConNo = p?.ConNo ?? 0,
                ThucThu = thucThu.FirstOrDefault(x => x.Thang == t)?.Tong ?? 0
            });
        }

        vm.TheoPhong = await _db.HoaDons.AsNoTracking()
            .Where(h => h.Nam == nam && h.TrangThai != TrangThaiHoaDon.DaHuy)
            .GroupBy(h => new { h.MaPhong, h.Phong.TenPhong })
            .Select(g => new DoanhThuPhongVM
            {
                MaPhong = g.Key.MaPhong, TenPhong = g.Key.TenPhong, SoHoaDon = g.Count(),
                TienPhong = g.Sum(h => h.TienPhong), DienNuoc = g.Sum(h => h.TienDien + h.TienNuoc), TienDichVu = g.Sum(h => h.TienDichVu),
                PhaiThu = g.Sum(h => h.TongTien), DaThu = g.Sum(h => h.DaThanhToan)
            }).OrderBy(x => x.TenPhong).ToListAsync();
        return vm;
    }

    // ===================== TRA CỨU LỊCH SỬ THUÊ =====================

    public async Task<List<TraCuuKhachVM>> TraCuuKhachAsync(string tuKhoa, DateTime? tuNgay, DateTime? denNgay)
    {
        var k = tuKhoa.Trim();
        var khachs = await _db.KhachThues.AsNoTracking()
            .Where(x => x.HoTen.Contains(k) || x.CCCD.Contains(k) || x.SoDienThoai.Contains(k))
            .OrderBy(x => x.HoTen).Take(50).ToListAsync();
        var ids = khachs.Select(x => x.MaKhachThue).ToList();

        var q = _db.HopDong_KhachThues.AsNoTracking().Include(x => x.HopDong).ThenInclude(h => h.Phong)
            .Where(x => ids.Contains(x.MaKhachThue));
        // Lọc các lần thuê giao với khoảng thời gian
        if (denNgay.HasValue) q = q.Where(x => x.NgayVao <= denNgay.Value.Date);
        if (tuNgay.HasValue) q = q.Where(x => x.NgayRa == null || x.NgayRa >= tuNgay.Value.Date);
        var lanThue = await q.OrderByDescending(x => x.NgayVao).ToListAsync();

        // Tiền đã trả / còn nợ: theo các hợp đồng khách đứng tên đại diện
        var tien = await _db.HoaDons.AsNoTracking()
            .Where(h => ids.Contains(h.HopDong.MaKhachDaiDien) && h.TrangThai != TrangThaiHoaDon.DaHuy)
            .GroupBy(h => h.HopDong.MaKhachDaiDien)
            .Select(g => new { Ma = g.Key, DaTra = g.Sum(h => h.DaThanhToan), No = g.Sum(h => h.TongTien - h.DaThanhToan) }).ToListAsync();

        return khachs.Select(kh =>
        {
            var lt = lanThue.Where(x => x.MaKhachThue == kh.MaKhachThue).ToList();
            var dangThue = lt.FirstOrDefault(x => x.NgayRa == null && x.HopDong.TrangThai == TrangThaiHopDong.HieuLuc);
            var t = tien.FirstOrDefault(x => x.Ma == kh.MaKhachThue);
            return new TraCuuKhachVM
            {
                Khach = kh, LanThue = lt, TongDaTra = t?.DaTra ?? 0, ConNo = t?.No ?? 0,
                DangThuePhong = dangThue?.HopDong.Phong.TenPhong
            };
        }).ToList();
    }

    public async Task<TraCuuPhongVM?> TraCuuPhongAsync(int maPhong, DateTime? tuNgay, DateTime? denNgay)
    {
        var phong = await _db.Phongs.AsNoTracking().Include(p => p.LoaiPhong).FirstOrDefaultAsync(p => p.MaPhong == maPhong);
        if (phong == null) return null;
        var q = _db.HopDongs.AsNoTracking().Include(h => h.KhachDaiDien)
            .Include(h => h.HopDong_KhachThues).ThenInclude(x => x.KhachThue)
            .Where(h => h.MaPhong == maPhong);
        if (denNgay.HasValue) q = q.Where(h => h.NgayBatDau <= denNgay.Value.Date);
        var hopDongs = await q.OrderByDescending(h => h.NgayBatDau).AsSplitQuery().ToListAsync();
        // Lọc hợp đồng còn kéo dài tới sau "từ ngày" (hợp đồng hiệu lực coi như chưa kết thúc)
        if (tuNgay.HasValue)
            hopDongs = hopDongs.Where(h => h.TrangThai == TrangThaiHopDong.HieuLuc
                                        || (h.NgayTraPhong ?? h.NgayKetThuc) >= tuNgay.Value.Date).ToList();
        var ids = hopDongs.Select(h => h.MaHopDong).ToList();
        // Doanh thu thu được = tổng tiền khách đã thanh toán cho các hóa đơn của từng hợp đồng
        var thu = await _db.ThanhToans.AsNoTracking().Where(t => ids.Contains(t.HoaDon.MaHopDong))
            .GroupBy(t => t.HoaDon.MaHopDong).Select(g => new { g.Key, Tong = g.Sum(t => t.SoTien) }).ToListAsync();
        return new TraCuuPhongVM
        {
            Phong = phong, HopDongs = hopDongs,
            DoanhThuTheoHopDong = ids.ToDictionary(id => id, id => thu.FirstOrDefault(x => x.Key == id)?.Tong ?? 0)
        };
    }
}
