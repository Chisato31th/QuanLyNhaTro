using Microsoft.EntityFrameworkCore;
using QuanLyNhaTro.Data;
using QuanLyNhaTro.Helpers;
using QuanLyNhaTro.Models.Entities;
using QuanLyNhaTro.Models.ViewModels;

namespace QuanLyNhaTro.Services;

/// <summary>Ghi chỉ số điện, nước theo kỳ và xem lịch sử.</summary>
public interface IChiSoService
{
    Task<ChiSoKyVM> BangGhiAsync(int thang, int nam);
    /// <summary>Lưu tất cả. Trả về bảng (đã gắn lỗi từng dòng nếu thất bại) và danh sách cảnh báo tiêu thụ bất thường.</summary>
    Task<(KetQua KetQua, ChiSoKyVM Bang, List<string> CanhBao)> LuuAsync(ChiSoLuuVM vm, string nguoiGhi);
    Task<ChiSoLichSuVM> LichSuAsync(int? maPhong);
}

public class ChiSoService : IChiSoService
{
    /// <summary>Ngưỡng cảnh báo: tiêu thụ lớn hơn N lần trung bình 3 kỳ trước.</summary>
    public const double HeSoCanhBao = 2.0;
    private readonly QuanLyNhaTroContext _db;
    public ChiSoService(QuanLyNhaTroContext db) => _db = db;

    public async Task<ChiSoKyVM> BangGhiAsync(int thang, int nam)
    {
        var vm = new ChiSoKyVM { Thang = thang, Nam = nam, LaTuongLai = Ky.LaTuongLai(thang, nam) };
        var kyHienTai = Ky.SoKy(thang, nam);

        // Tất cả hợp đồng hiệu lực trong kỳ; mỗi phòng lấy hợp đồng mới nhất
        var hopDongs = await _db.HopDongs.AsNoTracking().Include(h => h.Phong).Include(h => h.KhachDaiDien)
            .HieuLucTrongKy(thang, nam).ToListAsync();
        var theoPhong = hopDongs.GroupBy(h => h.MaPhong)
            .Select(g => g.OrderByDescending(h => h.NgayBatDau).First())
            .OrderBy(h => h.Phong.TenPhong).ToList();
        if (theoPhong.Count == 0) return vm;

        var maPhongs = theoPhong.Select(h => h.MaPhong).ToList();
        var chiSos = await _db.ChiSoDienNuocs.AsNoTracking().Where(c => maPhongs.Contains(c.MaPhong)).ToListAsync();
        var daLap = await _db.HoaDons.AsNoTracking()
            .Where(h => maPhongs.Contains(h.MaPhong) && h.Thang == thang && h.Nam == nam && h.TrangThai != TrangThaiHoaDon.DaHuy)
            .Select(h => h.MaPhong).Distinct().ToListAsync();

        foreach (var hd in theoPhong)
        {
            var csPhong = chiSos.Where(c => c.MaPhong == hd.MaPhong).ToList();
            var hienTai = csPhong.FirstOrDefault(c => c.Thang == thang && c.Nam == nam);
            var truoc = csPhong.Where(c => Ky.SoKy(c.Thang, c.Nam) < kyHienTai)
                .OrderByDescending(c => Ky.SoKy(c.Thang, c.Nam)).ToList();
            var dong = new ChiSoDongVM
            {
                MaPhong = hd.MaPhong, TenPhong = hd.Phong.TenPhong, MaHopDong = hd.MaHopDong, SoHopDong = hd.SoHopDong,
                NguoiDaiDien = hd.KhachDaiDien.HoTen, DaLapHoaDon = daLap.Contains(hd.MaPhong)
            };
            if (hienTai != null)
            {
                // Đã có bản ghi của kỳ -> chuyển sang chế độ sửa
                dong.MaChiSo = hienTai.MaChiSo;
                dong.CsDienCu = hienTai.ChiSoDienCu; dong.CsDienMoi = hienTai.ChiSoDienMoi;
                dong.CsNuocCu = hienTai.ChiSoNuocCu; dong.CsNuocMoi = hienTai.ChiSoNuocMoi;
                dong.GhiChu = hienTai.GhiChu;
            }
            else
            {
                // Chỉ số cũ = chỉ số mới của kỳ liền trước trong hợp đồng hiện tại; nếu chưa có thì lấy chỉ số ban đầu của hợp đồng
                var kyBatDauHd = Ky.SoKy(hd.NgayBatDau.Month, hd.NgayBatDau.Year);
                var kyTruoc = truoc.FirstOrDefault(c => Ky.SoKy(c.Thang, c.Nam) >= kyBatDauHd);
                dong.CsDienCu = kyTruoc?.ChiSoDienMoi ?? hd.ChiSoDienBanDau;
                dong.CsNuocCu = kyTruoc?.ChiSoNuocMoi ?? hd.ChiSoNuocBanDau;
            }
            var ba = truoc.Take(3).ToList();
            if (ba.Count > 0)
            {
                dong.TbDien = ba.Average(c => c.ChiSoDienMoi - c.ChiSoDienCu);
                dong.TbNuoc = ba.Average(c => c.ChiSoNuocMoi - c.ChiSoNuocCu);
            }
            vm.Dongs.Add(dong);
        }
        return vm;
    }

    public async Task<(KetQua KetQua, ChiSoKyVM Bang, List<string> CanhBao)> LuuAsync(ChiSoLuuVM vm, string nguoiGhi)
    {
        var canhBao = new List<string>();
        var bang = await BangGhiAsync(vm.Thang, vm.Nam);
        if (bang.LaTuongLai)
            return (KetQua.Loi($"Không được ghi chỉ số cho kỳ ở tương lai ({DinhDang.Ky(vm.Thang, vm.Nam)})."), bang, canhBao);

        // Gắn giá trị người dùng vừa nhập lên bảng (để hiển thị lại nếu lỗi)
        var nhap = vm.Dongs.GroupBy(d => d.MaPhong).ToDictionary(g => g.Key, g => g.First());
        foreach (var d in bang.Dongs)
        {
            if (!nhap.TryGetValue(d.MaPhong, out var n)) continue;
            if (d.DaLapHoaDon) continue; // giữ nguyên giá trị đã lưu
            d.CsDienMoi = n.CsDienMoi; d.CsNuocMoi = n.CsNuocMoi; d.GhiChu = n.GhiChu;
        }

        var kyHienTai = Ky.SoKy(vm.Thang, vm.Nam);
        var maPhongs = bang.Dongs.Select(d => d.MaPhong).ToList();
        var tatCaCs = await _db.ChiSoDienNuocs.Where(c => maPhongs.Contains(c.MaPhong)).ToListAsync();
        var hoaDonKy = await _db.HoaDons.Where(h => maPhongs.Contains(h.MaPhong) && h.TrangThai != TrangThaiHoaDon.DaHuy)
            .Select(h => new { h.MaPhong, h.Thang, h.Nam }).ToListAsync();

        var coLoi = false;
        var soLuu = 0;
        foreach (var d in bang.Dongs)
        {
            if (!nhap.TryGetValue(d.MaPhong, out var n)) continue;
            var hienTai = tatCaCs.FirstOrDefault(c => c.MaPhong == d.MaPhong && c.Thang == vm.Thang && c.Nam == vm.Nam);

            // Bỏ qua dòng để trống hoàn toàn
            if (n.CsDienMoi == null && n.CsNuocMoi == null) continue;
            if (n.CsDienMoi == null || n.CsNuocMoi == null) { d.Loi = "Nhập đủ chỉ số điện và nước mới."; coLoi = true; continue; }

            var khongDoi = hienTai != null && hienTai.ChiSoDienMoi == n.CsDienMoi && hienTai.ChiSoNuocMoi == n.CsNuocMoi
                           && (hienTai.GhiChu ?? "") == (n.GhiChu?.Trim() ?? "");
            if (khongDoi) continue;

            if (d.DaLapHoaDon) { d.Loi = "Kỳ này đã lập hóa đơn, không được sửa chỉ số (hủy hóa đơn trước nếu cần sửa)."; coLoi = true; continue; }
            if (n.CsDienMoi < d.CsDienCu) { d.Loi = $"Chỉ số điện mới ({n.CsDienMoi}) nhỏ hơn chỉ số cũ ({d.CsDienCu})."; coLoi = true; continue; }
            if (n.CsNuocMoi < d.CsNuocCu) { d.Loi = $"Chỉ số nước mới ({n.CsNuocMoi}) nhỏ hơn chỉ số cũ ({d.CsNuocCu})."; coLoi = true; continue; }

            // Nếu đã có kỳ sau: chỉ số cũ của kỳ sau phải khớp với chỉ số mới vừa sửa
            var kySau = tatCaCs.Where(c => c.MaPhong == d.MaPhong && Ky.SoKy(c.Thang, c.Nam) > kyHienTai)
                .OrderBy(c => Ky.SoKy(c.Thang, c.Nam)).FirstOrDefault();
            if (kySau != null && (kySau.ChiSoDienCu != n.CsDienMoi || kySau.ChiSoNuocCu != n.CsNuocMoi))
            {
                var kySauDaLap = hoaDonKy.Any(h => h.MaPhong == d.MaPhong && h.Thang == kySau.Thang && h.Nam == kySau.Nam);
                if (kySauDaLap) { d.Loi = $"Kỳ sau ({DinhDang.Ky(kySau.Thang, kySau.Nam)}) đã lập hóa đơn nên không thể đổi chỉ số mới của kỳ này."; coLoi = true; continue; }
                if (kySau.ChiSoDienMoi < n.CsDienMoi || kySau.ChiSoNuocMoi < n.CsNuocMoi)
                { d.Loi = $"Chỉ số mới vượt quá chỉ số đã ghi ở kỳ sau ({DinhDang.Ky(kySau.Thang, kySau.Nam)})."; coLoi = true; continue; }
                kySau.ChiSoDienCu = n.CsDienMoi!.Value;
                kySau.ChiSoNuocCu = n.CsNuocMoi!.Value;
            }

            if (hienTai == null)
            {
                hienTai = new ChiSoDienNuoc { MaPhong = d.MaPhong, Thang = vm.Thang, Nam = vm.Nam };
                _db.ChiSoDienNuocs.Add(hienTai);
            }
            hienTai.ChiSoDienCu = d.CsDienCu;
            hienTai.ChiSoDienMoi = n.CsDienMoi!.Value;
            hienTai.ChiSoNuocCu = d.CsNuocCu;
            hienTai.ChiSoNuocMoi = n.CsNuocMoi!.Value;
            hienTai.NgayGhi = DateTime.Today;
            hienTai.NguoiGhi = nguoiGhi;
            hienTai.GhiChu = string.IsNullOrWhiteSpace(n.GhiChu) ? null : n.GhiChu.Trim();
            soLuu++;

            // Cảnh báo (không chặn) khi tiêu thụ > 2 lần trung bình 3 kỳ trước
            var tieuThuDien = n.CsDienMoi.Value - d.CsDienCu;
            var tieuThuNuoc = n.CsNuocMoi.Value - d.CsNuocCu;
            if (d.TbDien is > 0 && tieuThuDien > HeSoCanhBao * d.TbDien)
                canhBao.Add($"{d.TenPhong}: điện tiêu thụ {tieuThuDien} kWh, gấp {tieuThuDien / d.TbDien.Value:0.0} lần trung bình 3 kỳ trước ({d.TbDien:0.#} kWh).");
            if (d.TbNuoc is > 0 && tieuThuNuoc > HeSoCanhBao * d.TbNuoc)
                canhBao.Add($"{d.TenPhong}: nước tiêu thụ {tieuThuNuoc} m³, gấp {tieuThuNuoc / d.TbNuoc.Value:0.0} lần trung bình 3 kỳ trước ({d.TbNuoc:0.#} m³).");
        }

        if (coLoi)
            return (KetQua.Loi("Có dòng nhập sai, chưa lưu dữ liệu nào. Vui lòng sửa các dòng được đánh dấu đỏ."), bang, new List<string>());
        if (soLuu == 0)
            return (KetQua.Ok("Không có thay đổi nào để lưu."), bang, canhBao);

        await using var tx = await _db.Database.BeginTransactionAsync();
        await _db.SaveChangesAsync();
        await tx.CommitAsync();
        return (KetQua.Ok($"Đã lưu chỉ số {soLuu} phòng cho kỳ {DinhDang.Ky(vm.Thang, vm.Nam)}."), bang, canhBao);
    }

    public async Task<ChiSoLichSuVM> LichSuAsync(int? maPhong)
    {
        var vm = new ChiSoLichSuVM
        {
            MaPhong = maPhong,
            Phongs = await _db.Phongs.AsNoTracking().OrderBy(p => p.TenPhong).ToListAsync()
        };
        if (maPhong.HasValue)
        {
            vm.Phong = vm.Phongs.FirstOrDefault(p => p.MaPhong == maPhong);
            vm.ChiSos = await _db.ChiSoDienNuocs.AsNoTracking().Where(c => c.MaPhong == maPhong)
                .OrderBy(c => c.Nam).ThenBy(c => c.Thang).ToListAsync();
            var ky = await _db.HoaDons.AsNoTracking().Where(h => h.MaPhong == maPhong && h.TrangThai != TrangThaiHoaDon.DaHuy)
                .Select(h => new { h.Nam, h.Thang }).ToListAsync();
            vm.KyDaLapHoaDon = ky.Select(x => (x.Nam, x.Thang)).ToHashSet();
        }
        return vm;
    }
}
