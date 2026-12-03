using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuanLyNhaTro.Helpers;
using QuanLyNhaTro.Models.ViewModels;
using QuanLyNhaTro.Services;

namespace QuanLyNhaTro.Controllers;

/// <summary>Đăng nhập, đăng xuất, đổi mật khẩu và quản lý tài khoản (Admin).</summary>
public class TaiKhoanController : Controller
{
    private readonly ITaiKhoanService _svc;
    public TaiKhoanController(ITaiKhoanService svc) => _svc = svc;

    // ===================== ĐĂNG NHẬP / ĐĂNG XUẤT =====================

    [AllowAnonymous]
    [HttpGet]
    public IActionResult DangNhap(string? returnUrl)
    {
        if (User.Identity?.IsAuthenticated == true) return RedirectToAction("Index", "Home");
        return View(new DangNhapVM { ReturnUrl = returnUrl });
    }

    [AllowAnonymous]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DangNhap(DangNhapVM vm)
    {
        if (!ModelState.IsValid) return View(vm);

        KetQua<Models.Entities.TaiKhoan> kq;
        try
        {
            kq = await _svc.DangNhapAsync(vm.TenDangNhap, vm.MatKhau);
        }
        catch (Exception ex) when (LoiCsdl.LaLoiKetNoi(ex))
        {
            // Không kết nối được CSDL: báo rõ ràng trên form thay vì văng ngoại lệ
            ModelState.AddModelError("", LoiCsdl.ThongBao);
            return View(vm);
        }
        if (!kq.ThanhCong || kq.DuLieu == null)
        {
            ModelState.AddModelError("", kq.ThongBao ?? "Đăng nhập thất bại.");
            return View(vm);
        }

        var tk = kq.DuLieu;
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, tk.MaTaiKhoan.ToString()),
            new(ClaimTypes.Name, tk.TenDangNhap),
            new(NguoiDungExtensions.ClaimHoTen, tk.HoTen),
            new(ClaimTypes.Role, tk.VaiTro)
        };
        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme));
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal,
            new AuthenticationProperties { IsPersistent = vm.GhiNho });

        TempData["ThanhCong"] = $"Xin chào {tk.HoTen}!";
        if (!string.IsNullOrEmpty(vm.ReturnUrl) && Url.IsLocalUrl(vm.ReturnUrl)) return Redirect(vm.ReturnUrl);
        return RedirectToAction("Index", "Home");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DangXuat()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction(nameof(DangNhap));
    }

    /// <summary>Trang 403 – không có quyền truy cập.</summary>
    [AllowAnonymous]
    public IActionResult KhongCoQuyen()
    {
        Response.StatusCode = 403;
        return View();
    }

    // ===================== ĐỔI MẬT KHẨU (người đang đăng nhập) =====================

    [HttpGet]
    public IActionResult DoiMatKhau() => View(new DoiMatKhauVM());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DoiMatKhau(DoiMatKhauVM vm)
    {
        if (!ModelState.IsValid) return View(vm);
        var kq = await _svc.DoiMatKhauAsync(User.MaTaiKhoan(), vm.MatKhauCu, vm.MatKhauMoi);
        if (!kq.ThanhCong)
        {
            ModelState.AddModelError(kq.TruongLoi, kq.ThongBao!);
            return View(vm);
        }
        TempData["ThanhCong"] = kq.ThongBao;
        return RedirectToAction("Index", "Home");
    }

    // ===================== QUẢN LÝ TÀI KHOẢN (Admin) =====================

    [Authorize(Roles = VaiTro.Admin)]
    public async Task<IActionResult> Index() => View(await _svc.DanhSachAsync());

    [Authorize(Roles = VaiTro.Admin)]
    [HttpGet]
    public IActionResult Them() => View(new TaiKhoanThemVM());

    [Authorize(Roles = VaiTro.Admin)]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Them(TaiKhoanThemVM vm)
    {
        if (!ModelState.IsValid) return View(vm);
        var kq = await _svc.ThemAsync(vm);
        if (!kq.ThanhCong)
        {
            ModelState.AddModelError(kq.TruongLoi, kq.ThongBao!);
            return View(vm);
        }
        TempData["ThanhCong"] = kq.ThongBao;
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = VaiTro.Admin)]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> KhoaMo(int id)
    {
        var kq = await _svc.KhoaMoAsync(id, User.MaTaiKhoan());
        TempData[kq.ThanhCong ? "ThanhCong" : "Loi"] = kq.ThongBao;
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = VaiTro.Admin)]
    [HttpGet]
    public async Task<IActionResult> DatLaiMatKhau(int id)
    {
        var tk = await _svc.LayAsync(id);
        if (tk == null) return NotFound();
        return View(new DatLaiMatKhauVM { MaTaiKhoan = tk.MaTaiKhoan, TenDangNhap = tk.TenDangNhap, HoTen = tk.HoTen });
    }

    [Authorize(Roles = VaiTro.Admin)]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DatLaiMatKhau(DatLaiMatKhauVM vm)
    {
        if (!ModelState.IsValid) return View(vm);
        var kq = await _svc.DatLaiMatKhauAsync(vm.MaTaiKhoan, vm.MatKhauMoi);
        TempData[kq.ThanhCong ? "ThanhCong" : "Loi"] = kq.ThongBao;
        return RedirectToAction(nameof(Index));
    }
}
