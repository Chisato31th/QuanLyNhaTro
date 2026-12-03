using Microsoft.EntityFrameworkCore;
using QuanLyNhaTro.Data;
using QuanLyNhaTro.Helpers;
using QuanLyNhaTro.Models.Entities;
using QuanLyNhaTro.Models.ViewModels;

namespace QuanLyNhaTro.Services;

/// <summary>Nghiệp vụ khách thuê.</summary>
public interface IKhachThueService
{
    Task<KhachThueIndexVM> DanhSachAsync(string? tuKhoa, string? tinhTrang, int trang);
    Task<KhachThue?> LayAsync(int id);
    Task<KhachThueChiTietVM?> ChiTietAsync(int id);
    Task<KetQua<KhachThue>> ThemAsync(KhachThueFormVM vm);
    Task<KetQua> SuaAsync(KhachThueFormVM vm);
    Task<KetQua> XoaAsync(int id);
    /// <summary>Khách hiện không ở trong hợp đồng hiệu lực nào.</summary>
    Task<List<KhachThue>> KhachRanhAsync();
}

public class KhachThueService : IKhachThueService
{
    public const int TuoiToiThieu = 16;
    private readonly QuanLyNhaTroContext _db;
    public KhachThueService(QuanLyNhaTroContext db) => _db = db;

    /// <summary>Các dòng "đang ở": chưa có ngày ra và hợp đồng còn hiệu lực.</summary>
    private IQueryable<HopDong_KhachThue> DangO()
        => _db.HopDong_KhachThues.Where(x => x.NgayRa == null && x.HopDong.TrangThai == TrangThaiHopDong.HieuLuc);

    public async Task<KhachThueIndexVM> DanhSachAsync(string? tuKhoa, string? tinhTrang, int trang)
    {
        var q = _db.KhachThues.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(tuKhoa))
        {
            var k = tuKhoa.Trim();
            q = q.Where(x => x.HoTen.Contains(k) || x.CCCD.Contains(k) || x.SoDienThoai.Contains(k));
        }
        if (tinhTrang == "dangThue")
            q = q.Where(x => x.HopDong_KhachThues.Any(h => h.NgayRa == null && h.HopDong.TrangThai == TrangThaiHopDong.HieuLuc));
        else if (tinhTrang == "daTraPhong")
            q = q.Where(x => x.HopDong_KhachThues.Any()
                          && !x.HopDong_KhachThues.Any(h => h.NgayRa == null && h.HopDong.TrangThai == TrangThaiHopDong.HieuLuc));

        var dong = q.OrderBy(x => x.HoTen).Select(x => new KhachThueDongVM
        {
            Khach = x,
            SoLanThue = x.HopDong_KhachThues.Count(h => h.HopDong.TrangThai != TrangThaiHopDong.DaHuy),
            PhongDangThue = x.HopDong_KhachThues.Where(h => h.NgayRa == null && h.HopDong.TrangThai == TrangThaiHopDong.HieuLuc)
                .Select(h => h.HopDong.Phong.TenPhong).FirstOrDefault(),
            MaHopDongDangThue = x.HopDong_KhachThues.Where(h => h.NgayRa == null && h.HopDong.TrangThai == TrangThaiHopDong.HieuLuc)
                .Select(h => (int?)h.MaHopDong).FirstOrDefault()
        });

        return new KhachThueIndexVM
        {
            TuKhoa = tuKhoa, TinhTrang = tinhTrang,
            Trang = await DanhSachTrang<KhachThueDongVM>.TaoAsync(dong, trang)
        };
    }

    public Task<KhachThue?> LayAsync(int id) => _db.KhachThues.AsNoTracking().FirstOrDefaultAsync(x => x.MaKhachThue == id);

    public async Task<KhachThueChiTietVM?> ChiTietAsync(int id)
    {
        var k = await LayAsync(id);
        if (k == null) return null;
        var lichSu = await _db.HopDong_KhachThues.AsNoTracking()
            .Include(x => x.HopDong).ThenInclude(h => h.Phong)
            .Where(x => x.MaKhachThue == id)
            .OrderByDescending(x => x.NgayVao).ToListAsync();

        // Tiền đã trả / còn nợ tính trên các hợp đồng mà khách là người đại diện (người chịu trách nhiệm thanh toán)
        var hoaDons = _db.HoaDons.Where(h => h.HopDong.MaKhachDaiDien == id && h.TrangThai != TrangThaiHoaDon.DaHuy);
        return new KhachThueChiTietVM
        {
            Khach = k,
            LichSuThue = lichSu,
            TongDaTra = await hoaDons.SumAsync(h => (decimal?)h.DaThanhToan) ?? 0,
            ConNo = await hoaDons.SumAsync(h => (decimal?)(h.TongTien - h.DaThanhToan)) ?? 0,
            CoTheXoa = lichSu.Count == 0 && !await _db.HopDongs.AnyAsync(h => h.MaKhachDaiDien == id)
        };
    }

    /// <summary>Kiểm tra nghiệp vụ chung cho thêm/sửa.</summary>
    private async Task<KetQua> KiemTraAsync(KhachThueFormVM vm)
    {
        var ns = vm.NgaySinh!.Value.Date;
        var homNay = DateTime.Today;
        if (ns > homNay) return KetQua.Loi("Ngày sinh không được ở tương lai.", nameof(vm.NgaySinh));
        var tuoi = homNay.Year - ns.Year;
        if (ns > homNay.AddYears(-tuoi)) tuoi--;
        if (tuoi < TuoiToiThieu) return KetQua.Loi($"Khách thuê phải từ {TuoiToiThieu} tuổi trở lên (hiện {tuoi} tuổi).", nameof(vm.NgaySinh));
        if (tuoi > 120) return KetQua.Loi("Ngày sinh không hợp lệ.", nameof(vm.NgaySinh));

        if (!string.IsNullOrEmpty(vm.GioiTinh) && !DanhMucGioiTinh.TatCa.Contains(vm.GioiTinh))
            return KetQua.Loi("Giới tính không hợp lệ.", nameof(vm.GioiTinh));

        var cccd = vm.CCCD.Trim();
        if (await _db.KhachThues.AnyAsync(x => x.CCCD == cccd && x.MaKhachThue != vm.MaKhachThue))
            return KetQua.Loi($"Số CCCD {cccd} đã tồn tại trong hệ thống.", nameof(vm.CCCD));
        return KetQua.Ok();
    }

    private static void GanGiaTri(KhachThue k, KhachThueFormVM vm)
    {
        k.HoTen = vm.HoTen.Trim();
        k.NgaySinh = vm.NgaySinh!.Value.Date;
        k.GioiTinh = string.IsNullOrEmpty(vm.GioiTinh) ? null : vm.GioiTinh;
        k.CCCD = vm.CCCD.Trim();
        k.SoDienThoai = vm.SoDienThoai.Trim();
        k.Email = string.IsNullOrWhiteSpace(vm.Email) ? null : vm.Email.Trim();
        k.QueQuan = vm.QueQuan?.Trim();
        k.NgheNghiep = vm.NgheNghiep?.Trim();
        k.GhiChu = vm.GhiChu?.Trim();
    }

    public async Task<KetQua<KhachThue>> ThemAsync(KhachThueFormVM vm)
    {
        var kt = await KiemTraAsync(vm);
        if (!kt.ThanhCong) return KetQua<KhachThue>.Loi(kt.ThongBao!, kt.TruongLoi);
        var k = new KhachThue { NgayTao = DateTime.Now };
        GanGiaTri(k, vm);
        _db.KhachThues.Add(k);
        await _db.SaveChangesAsync();
        return KetQua<KhachThue>.Ok(k, $"Đã thêm khách thuê {k.HoTen}.");
    }

    public async Task<KetQua> SuaAsync(KhachThueFormVM vm)
    {
        var k = await _db.KhachThues.FindAsync(vm.MaKhachThue);
        if (k == null) return KetQua.Loi("Không tìm thấy khách thuê.");
        var kt = await KiemTraAsync(vm);
        if (!kt.ThanhCong) return kt;
        GanGiaTri(k, vm);
        await _db.SaveChangesAsync();
        return KetQua.Ok($"Đã cập nhật thông tin khách {k.HoTen}.");
    }

    public async Task<KetQua> XoaAsync(int id)
    {
        var k = await _db.KhachThues.FindAsync(id);
        if (k == null) return KetQua.Loi("Không tìm thấy khách thuê.");
        if (await _db.HopDong_KhachThues.AnyAsync(x => x.MaKhachThue == id) || await _db.HopDongs.AnyAsync(h => h.MaKhachDaiDien == id))
            return KetQua.Loi($"Không thể xóa khách {k.HoTen} vì đã có tên trong hợp đồng.");
        _db.KhachThues.Remove(k);
        await _db.SaveChangesAsync();
        return KetQua.Ok($"Đã xóa khách thuê {k.HoTen}.");
    }

    public Task<List<KhachThue>> KhachRanhAsync()
    {
        var dangO = DangO();
        return _db.KhachThues.AsNoTracking()
            .Where(k => !dangO.Any(x => x.MaKhachThue == k.MaKhachThue))
            .OrderBy(k => k.HoTen).ToListAsync();
    }
}
