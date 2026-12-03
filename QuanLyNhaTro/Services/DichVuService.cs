using Microsoft.EntityFrameworkCore;
using QuanLyNhaTro.Data;
using QuanLyNhaTro.Helpers;
using QuanLyNhaTro.Models.Entities;
using QuanLyNhaTro.Models.ViewModels;

namespace QuanLyNhaTro.Services;

/// <summary>Cấu hình dịch vụ, đơn giá và lịch sử thay đổi giá.</summary>
public interface IDichVuService
{
    Task<DichVuIndexVM> DanhSachAsync();
    Task<List<DichVu>> TatCaAsync();
    Task<DichVu?> LayAsync(int id);
    Task<KetQua> ThemAsync(DichVuFormVM vm, string nguoiCapNhat);
    Task<KetQua> SuaAsync(DichVuFormVM vm, string nguoiCapNhat);
    Task<KetQua> BatTatAsync(int id);
    Task<KetQua> XoaAsync(int id);
    Task<LichSuGiaVM> LichSuGiaAsync(int? maDichVu, int trang);
}

public class DichVuService : IDichVuService
{
    private readonly QuanLyNhaTroContext _db;
    public DichVuService(QuanLyNhaTroContext db) => _db = db;

    public async Task<DichVuIndexVM> DanhSachAsync() => new()
    {
        DichVus = await _db.DichVus.AsNoTracking()
            .OrderByDescending(d => d.CachTinh == CachTinhDichVu.TheoChiSo).ThenBy(d => d.MaDichVu)
            .Select(d => new DichVuDongVM
            {
                DichVu = d,
                SoHopDongDangKy = d.HopDong_DichVus.Count(x => x.HopDong.TrangThai == TrangThaiHopDong.HieuLuc),
                DaCoTrongHoaDon = d.ChiTietHoaDons.Any()
            }).ToListAsync(),
        LoaiPhongs = await _db.LoaiPhongs.AsNoTracking().OrderBy(l => l.GiaThueMacDinh).ToListAsync(),
        Phongs = await _db.Phongs.AsNoTracking().Include(p => p.LoaiPhong).OrderBy(p => p.TenPhong).ToListAsync()
    };

    public Task<List<DichVu>> TatCaAsync() => _db.DichVus.AsNoTracking().OrderBy(d => d.MaDichVu).ToListAsync();

    public Task<DichVu?> LayAsync(int id) => _db.DichVus.AsNoTracking().FirstOrDefaultAsync(d => d.MaDichVu == id);

    public async Task<KetQua> ThemAsync(DichVuFormVM vm, string nguoiCapNhat)
    {
        var ma = vm.MaCode.Trim().ToUpperInvariant();
        if (await _db.DichVus.AnyAsync(d => d.MaCode == ma))
            return KetQua.Loi("Mã dịch vụ đã tồn tại.", nameof(vm.MaCode));
        if (!CachTinhDichVu.TatCa.Contains(vm.CachTinh))
            return KetQua.Loi("Cách tính không hợp lệ.", nameof(vm.CachTinh));
        // Chỉ điện và nước được tính theo chỉ số (vì chỉ có công tơ điện, đồng hồ nước)
        if (vm.CachTinh == CachTinhDichVu.TheoChiSo)
            return KetQua.Loi("Chỉ dịch vụ Điện (DIEN) và Nước (NUOC) được tính theo chỉ số.", nameof(vm.CachTinh));

        _db.DichVus.Add(new DichVu
        {
            MaCode = ma,
            TenDichVu = vm.TenDichVu.Trim(),
            DonViTinh = vm.DonViTinh.Trim(),
            DonGia = vm.DonGia!.Value,
            CachTinh = vm.CachTinh,
            DangApDung = vm.DangApDung,
            MoTa = vm.MoTa?.Trim()
        });
        await _db.SaveChangesAsync();
        return KetQua.Ok($"Đã thêm dịch vụ \"{vm.TenDichVu.Trim()}\".");
    }

    public async Task<KetQua> SuaAsync(DichVuFormVM vm, string nguoiCapNhat)
    {
        var dv = await _db.DichVus.FindAsync(vm.MaDichVu);
        if (dv == null) return KetQua.Loi("Không tìm thấy dịch vụ.");

        var batBuoc = DichVuBatBuoc.LaBatBuoc(dv.MaCode);
        var ma = vm.MaCode.Trim().ToUpperInvariant();

        if (batBuoc)
        {
            // DIEN và NUOC: không được đổi MaCode, CachTinh và không được ngưng áp dụng
            if (ma != dv.MaCode) return KetQua.Loi($"Không được đổi mã của dịch vụ bắt buộc {dv.MaCode}.", nameof(vm.MaCode));
            if (vm.CachTinh != dv.CachTinh) return KetQua.Loi($"Không được đổi cách tính của dịch vụ bắt buộc {dv.MaCode}.", nameof(vm.CachTinh));
            if (!vm.DangApDung) return KetQua.Loi("Điện và nước luôn được áp dụng, không thể ngưng.", nameof(vm.DangApDung));
        }
        else
        {
            if (await _db.DichVus.AnyAsync(d => d.MaCode == ma && d.MaDichVu != dv.MaDichVu))
                return KetQua.Loi("Mã dịch vụ đã tồn tại.", nameof(vm.MaCode));
            if (DichVuBatBuoc.LaBatBuoc(ma))
                return KetQua.Loi($"Mã {ma} dành riêng cho dịch vụ bắt buộc.", nameof(vm.MaCode));
            if (!CachTinhDichVu.TatCa.Contains(vm.CachTinh) || vm.CachTinh == CachTinhDichVu.TheoChiSo)
                return KetQua.Loi("Chỉ dịch vụ Điện (DIEN) và Nước (NUOC) được tính theo chỉ số.", nameof(vm.CachTinh));
        }

        await using var tx = await _db.Database.BeginTransactionAsync();

        // Đổi đơn giá -> ghi lịch sử. Giá mới chỉ áp dụng cho hóa đơn lập sau thời điểm này;
        // hóa đơn cũ giữ nguyên vì đơn giá đã lưu trong ChiTietHoaDon.
        var doiGia = vm.DonGia!.Value != dv.DonGia;
        if (doiGia)
        {
            _db.LichSuGiaDichVus.Add(new LichSuGiaDichVu
            {
                MaDichVu = dv.MaDichVu,
                GiaCu = dv.DonGia,
                GiaMoi = vm.DonGia.Value,
                NgayApDung = DateTime.Today,
                NguoiCapNhat = nguoiCapNhat,
                GhiChu = string.IsNullOrWhiteSpace(vm.GhiChuThayDoiGia) ? null : vm.GhiChuThayDoiGia.Trim()
            });
        }

        // Đổi cách tính sang TheoNguoi/TheoPhong: cập nhật lại số lượng trong hợp đồng hiệu lực cho đúng quy tắc
        if (!batBuoc && vm.CachTinh != dv.CachTinh)
        {
            var dangKy = await _db.HopDong_DichVus.Include(x => x.HopDong)
                .Where(x => x.MaDichVu == dv.MaDichVu && x.HopDong.TrangThai == TrangThaiHopDong.HieuLuc).ToListAsync();
            foreach (var x in dangKy)
            {
                if (vm.CachTinh == CachTinhDichVu.TheoPhong) x.SoLuong = 1;
                else if (vm.CachTinh == CachTinhDichVu.TheoNguoi) x.SoLuong = x.HopDong.SoNguoiO;
            }
        }

        dv.MaCode = ma;
        dv.TenDichVu = vm.TenDichVu.Trim();
        dv.DonViTinh = vm.DonViTinh.Trim();
        dv.DonGia = vm.DonGia.Value;
        dv.CachTinh = vm.CachTinh;
        dv.DangApDung = batBuoc || vm.DangApDung;
        dv.MoTa = vm.MoTa?.Trim();

        await _db.SaveChangesAsync();
        await tx.CommitAsync();
        return KetQua.Ok(doiGia
            ? $"Đã cập nhật dịch vụ \"{dv.TenDichVu}\" và ghi lịch sử đổi giá. Giá mới áp dụng cho các hóa đơn lập từ hôm nay."
            : $"Đã cập nhật dịch vụ \"{dv.TenDichVu}\".");
    }

    public async Task<KetQua> BatTatAsync(int id)
    {
        var dv = await _db.DichVus.FindAsync(id);
        if (dv == null) return KetQua.Loi("Không tìm thấy dịch vụ.");
        if (DichVuBatBuoc.LaBatBuoc(dv.MaCode) && dv.DangApDung)
            return KetQua.Loi("Điện và nước luôn được áp dụng, không thể ngưng.");
        dv.DangApDung = !dv.DangApDung;
        await _db.SaveChangesAsync();
        return KetQua.Ok(dv.DangApDung ? $"Đã bật áp dụng dịch vụ \"{dv.TenDichVu}\"." : $"Đã ngưng áp dụng dịch vụ \"{dv.TenDichVu}\". Các hóa đơn lập sau sẽ không tính dịch vụ này.");
    }

    public async Task<KetQua> XoaAsync(int id)
    {
        var dv = await _db.DichVus.FindAsync(id);
        if (dv == null) return KetQua.Loi("Không tìm thấy dịch vụ.");
        if (DichVuBatBuoc.LaBatBuoc(dv.MaCode))
            return KetQua.Loi($"Không được xóa dịch vụ bắt buộc {dv.MaCode}.");
        if (await _db.ChiTietHoaDons.AnyAsync(c => c.MaDichVu == id))
            return KetQua.Loi($"Dịch vụ \"{dv.TenDichVu}\" đã xuất hiện trong hóa đơn nên không được xóa, chỉ được ngưng áp dụng.");
        if (await _db.HopDong_DichVus.AnyAsync(x => x.MaDichVu == id))
            return KetQua.Loi($"Dịch vụ \"{dv.TenDichVu}\" đang được đăng ký trong hợp đồng nên không được xóa, chỉ được ngưng áp dụng.");

        await using var tx = await _db.Database.BeginTransactionAsync();
        _db.LichSuGiaDichVus.RemoveRange(_db.LichSuGiaDichVus.Where(x => x.MaDichVu == id));
        _db.DichVus.Remove(dv);
        await _db.SaveChangesAsync();
        await tx.CommitAsync();
        return KetQua.Ok($"Đã xóa dịch vụ \"{dv.TenDichVu}\".");
    }

    public async Task<LichSuGiaVM> LichSuGiaAsync(int? maDichVu, int trang)
    {
        var q = _db.LichSuGiaDichVus.AsNoTracking().Include(x => x.DichVu).AsQueryable();
        if (maDichVu.HasValue) q = q.Where(x => x.MaDichVu == maDichVu);
        q = q.OrderByDescending(x => x.NgayApDung).ThenByDescending(x => x.MaLichSu);
        return new LichSuGiaVM
        {
            MaDichVu = maDichVu,
            DichVus = await TatCaAsync(),
            Trang = await DanhSachTrang<LichSuGiaDichVu>.TaoAsync(q, trang)
        };
    }
}
