using Microsoft.AspNetCore.Mvc;
using QuanLyNhaTro.Helpers;
using QuanLyNhaTro.Services;

namespace QuanLyNhaTro.Controllers;

/// <summary>Công nợ – dữ liệu lấy từ view vw_CongNo.</summary>
public class CongNoController : Controller
{
    private readonly IThanhToanService _svc;
    public CongNoController(IThanhToanService svc) => _svc = svc;

    public async Task<IActionResult> Index(int? maPhong, bool chiQuaHan = false, int trang = 1)
        => View(await _svc.CongNoAsync(maPhong, chiQuaHan, trang));

    public async Task<IActionResult> XuatExcel(int? maPhong, bool chiQuaHan = false)
    {
        var ds = await _svc.TatCaCongNoAsync(maPhong, chiQuaHan);
        var file = Helpers.XuatExcel.Tao("BÁO CÁO CÔNG NỢ",
            new[] { "Số hóa đơn", "Kỳ", "Phòng", "Số HĐ thuê", "Người đại diện", "Điện thoại", "Tổng tiền", "Đã thu", "Còn nợ", "Hạn thanh toán", "Số ngày quá hạn" },
            ds.Select(x => new object?[] { x.SoHoaDon, DinhDang.Ky(x.Thang, x.Nam), x.TenPhong, x.SoHopDong, x.NguoiDaiDien, x.SoDienThoai,
                x.TongTien, x.DaThanhToan, x.ConNo, x.HanThanhToan, x.SoNgayQuaHan }),
            new HashSet<int> { 6, 7, 8 },
            new object?[] { "TỔNG", null, null, null, null, null, ds.Sum(x => x.TongTien), ds.Sum(x => x.DaThanhToan), ds.Sum(x => x.ConNo), null, null });
        return File(file, Helpers.XuatExcel.ContentType, $"CongNo_{DateTime.Now:yyyyMMddHHmm}.xlsx");
    }
}
