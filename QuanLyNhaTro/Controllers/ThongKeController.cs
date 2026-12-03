using Microsoft.AspNetCore.Mvc;
using QuanLyNhaTro.Helpers;
using QuanLyNhaTro.Services;

namespace QuanLyNhaTro.Controllers;

/// <summary>Thống kê phòng trống, tỉ lệ lấp đầy và doanh thu.</summary>
public class ThongKeController : Controller
{
    private readonly IThongKeService _svc;
    public ThongKeController(IThongKeService svc) => _svc = svc;

    /// <summary>Thống kê phòng trống và tỉ lệ lấp đầy.</summary>
    public async Task<IActionResult> Index() => View(await _svc.PhongAsync());

    /// <summary>Thống kê doanh thu theo năm.</summary>
    public async Task<IActionResult> DoanhThu(int? nam) => View(await _svc.DoanhThuAsync(nam ?? DateTime.Today.Year));

    public async Task<IActionResult> XuatExcelDoanhThu(int? nam)
    {
        var vm = await _svc.DoanhThuAsync(nam ?? DateTime.Today.Year);
        var tong = vm.Tong;
        var file = XuatExcel.Tao($"DOANH THU NĂM {vm.Nam} (phát sinh theo kỳ hóa đơn & thực thu theo ngày thanh toán)",
            new[] { "Tháng", "Số HĐ", "Tiền phòng", "Tiền điện", "Tiền nước", "Dịch vụ", "Giảm trừ", "Phải thu", "Đã thu (theo kỳ)", "Còn nợ", "Thực thu theo ngày TT" },
            vm.Thangs.Select(t => new object?[] { $"{t.Thang:00}/{vm.Nam}", t.SoHoaDon, t.TienPhong, t.TienDien, t.TienNuoc, t.TienDichVu, t.GiamTru, t.PhaiThu, t.DaThu, t.ConNo, t.ThucThu }),
            new HashSet<int> { 2, 3, 4, 5, 6, 7, 8, 9, 10 },
            new object?[] { "CẢ NĂM", tong.SoHoaDon, tong.TienPhong, tong.TienDien, tong.TienNuoc, tong.TienDichVu, tong.GiamTru, tong.PhaiThu, tong.DaThu, tong.ConNo, tong.ThucThu });
        return File(file, XuatExcel.ContentType, $"DoanhThu_{vm.Nam}.xlsx");
    }
}
