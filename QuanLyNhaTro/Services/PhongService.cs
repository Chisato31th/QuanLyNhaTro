using Microsoft.EntityFrameworkCore;
using QuanLyNhaTro.Data;
using QuanLyNhaTro.Helpers;
using QuanLyNhaTro.Models.Entities;
using QuanLyNhaTro.Models.ViewModels;

namespace QuanLyNhaTro.Services;

/// <summary>Nghiệp vụ loại phòng và phòng.</summary>
public interface IPhongService
{
    // Loại phòng
    Task<List<LoaiPhongDongVM>> DanhSachLoaiAsync();
    Task<List<LoaiPhong>> TatCaLoaiAsync();
    Task<LoaiPhong?> LayLoaiAsync(int id);
    Task<KetQua> ThemLoaiAsync(LoaiPhongFormVM vm);
    Task<KetQua> SuaLoaiAsync(LoaiPhongFormVM vm);
    Task<KetQua> XoaLoaiAsync(int id);

    // Phòng
    Task<PhongIndexVM> DanhSachAsync(PhongLocVM loc);
    Task<Phong?> LayAsync(int id);
    Task<PhongChiTietVM?> ChiTietAsync(int id);
    Task<KetQua<int>> ThemAsync(PhongFormVM vm);
    Task<KetQua> SuaAsync(PhongFormVM vm);
    Task<KetQua> XoaAsync(int id);
}

public class PhongService : IPhongService
{
    private readonly QuanLyNhaTroContext _db;
    public PhongService(QuanLyNhaTroContext db) => _db = db;

    // ===================== LOẠI PHÒNG =====================

    public async Task<List<LoaiPhongDongVM>> DanhSachLoaiAsync()
        => await _db.LoaiPhongs.AsNoTracking()
            .OrderBy(x => x.GiaThueMacDinh)
            .Select(x => new LoaiPhongDongVM
            {
                LoaiPhong = x,
                SoPhong = x.Phongs.Count,
                SoPhongDangThue = x.Phongs.Count(p => p.TrangThai == TrangThaiPhong.DangThue)
            }).ToListAsync();

    public Task<List<LoaiPhong>> TatCaLoaiAsync()
        => _db.LoaiPhongs.AsNoTracking().OrderBy(x => x.GiaThueMacDinh).ToListAsync();

    public Task<LoaiPhong?> LayLoaiAsync(int id)
        => _db.LoaiPhongs.AsNoTracking().FirstOrDefaultAsync(x => x.MaLoaiPhong == id);

    public async Task<KetQua> ThemLoaiAsync(LoaiPhongFormVM vm)
    {
        var ten = vm.TenLoaiPhong.Trim();
        if (await _db.LoaiPhongs.AnyAsync(x => x.TenLoaiPhong == ten))
            return KetQua.Loi("Tên loại phòng đã tồn tại.", nameof(vm.TenLoaiPhong));
        _db.LoaiPhongs.Add(new LoaiPhong
        {
            TenLoaiPhong = ten,
            DienTich = vm.DienTich!.Value,
            SoNguoiToiDa = vm.SoNguoiToiDa!.Value,
            GiaThueMacDinh = vm.GiaThueMacDinh!.Value,
            MoTa = vm.MoTa?.Trim()
        });
        await _db.SaveChangesAsync();
        return KetQua.Ok($"Đã thêm loại phòng \"{ten}\".");
    }

    public async Task<KetQua> SuaLoaiAsync(LoaiPhongFormVM vm)
    {
        var lp = await _db.LoaiPhongs.FindAsync(vm.MaLoaiPhong);
        if (lp == null) return KetQua.Loi("Không tìm thấy loại phòng.");
        var ten = vm.TenLoaiPhong.Trim();
        if (await _db.LoaiPhongs.AnyAsync(x => x.TenLoaiPhong == ten && x.MaLoaiPhong != vm.MaLoaiPhong))
            return KetQua.Loi("Tên loại phòng đã tồn tại.", nameof(vm.TenLoaiPhong));

        // Không cho giảm số người tối đa thấp hơn số người đang ở của hợp đồng hiệu lực thuộc loại này
        var soNguoiMax = await _db.HopDongs
            .Where(h => h.TrangThai == TrangThaiHopDong.HieuLuc && h.Phong.MaLoaiPhong == lp.MaLoaiPhong)
            .Select(h => (int?)h.SoNguoiO).MaxAsync() ?? 0;
        if (vm.SoNguoiToiDa < soNguoiMax)
            return KetQua.Loi($"Đang có hợp đồng hiệu lực với {soNguoiMax} người ở trong loại phòng này, không thể giảm số người tối đa xuống {vm.SoNguoiToiDa}.", nameof(vm.SoNguoiToiDa));

        lp.TenLoaiPhong = ten;
        lp.DienTich = vm.DienTich!.Value;
        lp.SoNguoiToiDa = vm.SoNguoiToiDa!.Value;
        lp.GiaThueMacDinh = vm.GiaThueMacDinh!.Value;
        lp.MoTa = vm.MoTa?.Trim();
        await _db.SaveChangesAsync();
        return KetQua.Ok($"Đã cập nhật loại phòng \"{ten}\". (Giá thuê của các phòng hiện có không thay đổi.)");
    }

    public async Task<KetQua> XoaLoaiAsync(int id)
    {
        var lp = await _db.LoaiPhongs.FindAsync(id);
        if (lp == null) return KetQua.Loi("Không tìm thấy loại phòng.");
        var soPhong = await _db.Phongs.CountAsync(p => p.MaLoaiPhong == id);
        if (soPhong > 0)
            return KetQua.Loi($"Không thể xóa: loại phòng \"{lp.TenLoaiPhong}\" đang được {soPhong} phòng sử dụng.");
        _db.LoaiPhongs.Remove(lp);
        await _db.SaveChangesAsync();
        return KetQua.Ok($"Đã xóa loại phòng \"{lp.TenLoaiPhong}\".");
    }

    // ===================== PHÒNG =====================

    public async Task<PhongIndexVM> DanhSachAsync(PhongLocVM loc)
    {
        var q = _db.vw_TinhTrangPhongs.AsNoTracking().AsQueryable();
        if (loc.Tang.HasValue) q = q.Where(x => x.Tang == loc.Tang);
        if (loc.MaLoaiPhong.HasValue) q = q.Where(x => x.MaLoaiPhong == loc.MaLoaiPhong);
        if (!string.IsNullOrEmpty(loc.TrangThai)) q = q.Where(x => x.TrangThai == loc.TrangThai);
        if (loc.GiaTu.HasValue) q = q.Where(x => x.GiaThue >= loc.GiaTu);
        if (loc.GiaDen.HasValue) q = q.Where(x => x.GiaThue <= loc.GiaDen);
        if (!string.IsNullOrWhiteSpace(loc.TuKhoa))
        {
            var tk = loc.TuKhoa.Trim();
            q = q.Where(x => x.TenPhong.Contains(tk));
        }
        q = q.OrderBy(x => x.Tang).ThenBy(x => x.TenPhong);

        var vm = new PhongIndexVM
        {
            Loc = loc,
            LoaiPhongs = await TatCaLoaiAsync(),
            Tangs = await _db.Phongs.AsNoTracking().Select(p => p.Tang).Distinct().OrderBy(t => t).ToListAsync()
        };
        if (loc.CheDo == "bang")
            vm.TrangBang = await DanhSachTrang<vw_TinhTrangPhong>.TaoAsync(q, loc.Trang);
        else
            vm.TatCa = await q.ToListAsync();
        return vm;
    }

    public Task<Phong?> LayAsync(int id)
        => _db.Phongs.AsNoTracking().Include(p => p.LoaiPhong).FirstOrDefaultAsync(p => p.MaPhong == id);

    public async Task<PhongChiTietVM?> ChiTietAsync(int id)
    {
        var phong = await LayAsync(id);
        if (phong == null) return null;

        var hopDongs = await _db.HopDongs.AsNoTracking()
            .Include(h => h.KhachDaiDien)
            .Include(h => h.HopDong_KhachThues).ThenInclude(x => x.KhachThue)
            .Include(h => h.HopDong_DichVus).ThenInclude(x => x.DichVu)
            .Where(h => h.MaPhong == id)
            .OrderByDescending(h => h.NgayBatDau)
            .ToListAsync();

        var hienTai = hopDongs.FirstOrDefault(h => h.TrangThai == TrangThaiHopDong.HieuLuc);
        return new PhongChiTietVM
        {
            Phong = phong,
            HopDongHienTai = hienTai,
            NguoiDangO = hienTai?.HopDong_KhachThues.Where(x => x.NgayRa == null)
                .OrderByDescending(x => x.LaNguoiDaiDien).ThenBy(x => x.NgayVao).ToList() ?? new(),
            LichSuHopDong = hopDongs,
            ChiSos = await _db.ChiSoDienNuocs.AsNoTracking().Where(c => c.MaPhong == id)
                .OrderByDescending(c => c.Nam).ThenByDescending(c => c.Thang).Take(12).ToListAsync(),
            HoaDonGanDay = await _db.HoaDons.AsNoTracking().Where(h => h.MaPhong == id)
                .OrderByDescending(h => h.Nam).ThenByDescending(h => h.Thang).ThenByDescending(h => h.MaHoaDon).Take(6).ToListAsync(),
            CoTheXoa = hopDongs.Count == 0 && !await _db.ChiSoDienNuocs.AnyAsync(c => c.MaPhong == id)
        };
    }

    private async Task<KetQua> KiemTraChungAsync(PhongFormVM vm)
    {
        var ten = vm.TenPhong.Trim();
        if (await _db.Phongs.AnyAsync(p => p.TenPhong == ten && p.MaPhong != vm.MaPhong))
            return KetQua.Loi($"Tên phòng \"{ten}\" đã tồn tại.", nameof(vm.TenPhong));
        if (!await _db.LoaiPhongs.AnyAsync(l => l.MaLoaiPhong == vm.MaLoaiPhong))
            return KetQua.Loi("Loại phòng không hợp lệ.", nameof(vm.MaLoaiPhong));
        return KetQua.Ok();
    }

    public async Task<KetQua<int>> ThemAsync(PhongFormVM vm)
    {
        var kt = await KiemTraChungAsync(vm);
        if (!kt.ThanhCong) return KetQua<int>.Loi(kt.ThongBao!, kt.TruongLoi);

        // Phòng mới chỉ được ở trạng thái Trống hoặc Bảo trì
        var trangThai = vm.TrangThai == TrangThaiPhong.BaoTri ? TrangThaiPhong.BaoTri : TrangThaiPhong.Trong;
        var p = new Phong
        {
            TenPhong = vm.TenPhong.Trim(),
            MaLoaiPhong = vm.MaLoaiPhong!.Value,
            Tang = vm.Tang!.Value,
            GiaThue = vm.GiaThue!.Value,
            TrangThai = trangThai,
            GhiChu = vm.GhiChu?.Trim()
        };
        _db.Phongs.Add(p);
        await _db.SaveChangesAsync();
        return KetQua<int>.Ok(p.MaPhong, $"Đã thêm phòng {p.TenPhong}.");
    }

    public async Task<KetQua> SuaAsync(PhongFormVM vm)
    {
        var p = await _db.Phongs.FindAsync(vm.MaPhong);
        if (p == null) return KetQua.Loi("Không tìm thấy phòng.");
        var kt = await KiemTraChungAsync(vm);
        if (!kt.ThanhCong) return kt;

        var coHopDongHieuLuc = await _db.HopDongs.AnyAsync(h => h.MaPhong == p.MaPhong && h.TrangThai == TrangThaiHopDong.HieuLuc);

        // Đổi loại phòng: số người đang ở không được vượt sức chứa loại mới
        if (coHopDongHieuLuc && vm.MaLoaiPhong != p.MaLoaiPhong)
        {
            var soNguoi = await _db.HopDongs.Where(h => h.MaPhong == p.MaPhong && h.TrangThai == TrangThaiHopDong.HieuLuc)
                .Select(h => h.SoNguoiO).FirstAsync();
            var toiDa = await _db.LoaiPhongs.Where(l => l.MaLoaiPhong == vm.MaLoaiPhong).Select(l => l.SoNguoiToiDa).FirstAsync();
            if (soNguoi > toiDa)
                return KetQua.Loi($"Phòng đang có {soNguoi} người ở, loại phòng mới chỉ cho tối đa {toiDa} người.", nameof(vm.MaLoaiPhong));
        }

        // Quy tắc trạng thái: DangThue do hệ thống đặt; chỉ chuyển tay Trong <-> BaoTri khi không có hợp đồng hiệu lực
        if (p.TrangThai == TrangThaiPhong.DangThue || coHopDongHieuLuc)
        {
            if (vm.TrangThai != p.TrangThai && vm.TrangThai != TrangThaiPhong.DangThue)
                return KetQua.Loi("Phòng đang có hợp đồng hiệu lực nên không thể đổi trạng thái thủ công.", nameof(vm.TrangThai));
        }
        else
        {
            if (vm.TrangThai != TrangThaiPhong.Trong && vm.TrangThai != TrangThaiPhong.BaoTri)
                return KetQua.Loi("Chỉ được chọn trạng thái Trống hoặc Bảo trì. Trạng thái Đang thuê do hệ thống tự đặt khi lập hợp đồng.", nameof(vm.TrangThai));
            p.TrangThai = vm.TrangThai;
        }

        p.TenPhong = vm.TenPhong.Trim();
        p.MaLoaiPhong = vm.MaLoaiPhong!.Value;
        p.Tang = vm.Tang!.Value;
        p.GiaThue = vm.GiaThue!.Value;   // Không ảnh hưởng giá trong hợp đồng đang hiệu lực
        p.GhiChu = vm.GhiChu?.Trim();
        await _db.SaveChangesAsync();
        return KetQua.Ok($"Đã cập nhật phòng {p.TenPhong}.");
    }

    public async Task<KetQua> XoaAsync(int id)
    {
        var p = await _db.Phongs.FindAsync(id);
        if (p == null) return KetQua.Loi("Không tìm thấy phòng.");
        if (await _db.HopDongs.AnyAsync(h => h.MaPhong == id))
            return KetQua.Loi($"Không thể xóa phòng {p.TenPhong} vì phòng đã từng có hợp đồng.");
        if (await _db.ChiSoDienNuocs.AnyAsync(c => c.MaPhong == id) || await _db.HoaDons.AnyAsync(h => h.MaPhong == id))
            return KetQua.Loi($"Không thể xóa phòng {p.TenPhong} vì đã có dữ liệu chỉ số/hóa đơn.");
        _db.Phongs.Remove(p);
        await _db.SaveChangesAsync();
        return KetQua.Ok($"Đã xóa phòng {p.TenPhong}.");
    }
}
