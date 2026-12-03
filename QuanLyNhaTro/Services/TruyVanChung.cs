using QuanLyNhaTro.Helpers;
using QuanLyNhaTro.Models.Entities;

namespace QuanLyNhaTro.Services;

/// <summary>Các truy vấn dùng chung giữa nhiều service.</summary>
public static class TruyVanChung
{
    /// <summary>
    /// Hợp đồng "hiệu lực trong kỳ": không bị hủy, bắt đầu trước hoặc trong tháng của kỳ
    /// và chưa trả phòng trước ngày đầu kỳ (khớp với cách script SQL lập hóa đơn mẫu).
    /// </summary>
    public static IQueryable<HopDong> HieuLucTrongKy(this IQueryable<HopDong> q, int thang, int nam)
    {
        var dau = Ky.DauKy(thang, nam);
        var cuoi = Ky.CuoiKy(thang, nam);
        return q.Where(h => h.TrangThai != TrangThaiHopDong.DaHuy
                         && h.NgayBatDau <= cuoi
                         && (h.NgayTraPhong == null || h.NgayTraPhong >= dau));
    }
}
