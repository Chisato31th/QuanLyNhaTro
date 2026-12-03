using Microsoft.AspNetCore.Mvc;
using QuanLyNhaTro.Models.ViewModels;
using QuanLyNhaTro.Services;

namespace QuanLyNhaTro.Controllers;

/// <summary>Tra cứu lịch sử thuê theo khách hoặc theo phòng.</summary>
public class TraCuuController : Controller
{
    private readonly IThongKeService _svc;
    public TraCuuController(IThongKeService svc) => _svc = svc;

    public async Task<IActionResult> Index(string? tab, string? tuKhoa, int? maPhong, DateTime? tuNgay, DateTime? denNgay)
    {
        var vm = new TraCuuVM
        {
            Tab = tab == "phong" ? "phong" : "khach",
            TuKhoa = tuKhoa, MaPhong = maPhong, TuNgay = tuNgay, DenNgay = denNgay,
            Phongs = await _svc.DanhSachPhongAsync()
        };
        if (tuNgay.HasValue && denNgay.HasValue && tuNgay > denNgay)
        {
            TempData["Loi"] = "\"Từ ngày\" phải trước hoặc bằng \"Đến ngày\".";
            return View(vm);
        }
        if (vm.Tab == "khach" && !string.IsNullOrWhiteSpace(tuKhoa))
        {
            vm.KetQuaKhach = await _svc.TraCuuKhachAsync(tuKhoa, tuNgay, denNgay);
            vm.DaTim = true;
        }
        else if (vm.Tab == "phong" && maPhong.HasValue)
        {
            vm.KetQuaPhong = await _svc.TraCuuPhongAsync(maPhong.Value, tuNgay, denNgay);
            vm.DaTim = true;
        }
        return View(vm);
    }
}
