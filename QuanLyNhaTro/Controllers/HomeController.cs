using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using QuanLyNhaTro.Models;
using QuanLyNhaTro.Services;

namespace QuanLyNhaTro.Controllers;

public class HomeController : Controller
{
    private readonly ILogger<HomeController> _logger;
    private readonly IWebHostEnvironment _env;
    private readonly IThongKeService _thongKe;

    public HomeController(ILogger<HomeController> logger, IWebHostEnvironment env, IThongKeService thongKe)
    {
        _logger = logger;
        _env = env;
        _thongKe = thongKe;
    }

    /// <summary>Dashboard – trang chủ sau khi đăng nhập.</summary>
    public async Task<IActionResult> Index() => View(await _thongKe.DashboardAsync());

    /// <summary>Trang lỗi thân thiện khi có ngoại lệ chưa xử lý.</summary>
    [AllowAnonymous]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        var loi = HttpContext.Features.Get<IExceptionHandlerPathFeature>();
        if (loi?.Error != null) _logger.LogError(loi.Error, "Lỗi tại {Path}", loi.Path);
        return View(new ErrorViewModel
        {
            RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier,
            ChiTiet = _env.IsDevelopment() ? loi?.Error?.ToString() : null,
            LoiKetNoiCsdl = Helpers.LoiCsdl.LaLoiKetNoi(loi?.Error)
        });
    }

    /// <summary>Trang lỗi theo mã HTTP (404, 403...).</summary>
    [AllowAnonymous]
    public IActionResult MaLoi(int id)
    {
        if (id == 403) return RedirectToAction("KhongCoQuyen", "TaiKhoan");
        ViewBag.MaLoi = id;
        return View();
    }
}
