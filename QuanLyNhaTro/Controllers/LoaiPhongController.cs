using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuanLyNhaTro.Helpers;
using QuanLyNhaTro.Models.ViewModels;
using QuanLyNhaTro.Services;

namespace QuanLyNhaTro.Controllers;

public class LoaiPhongController : Controller
{
    private readonly IPhongService _svc;
    public LoaiPhongController(IPhongService svc) => _svc = svc;

    public async Task<IActionResult> Index() => View(await _svc.DanhSachLoaiAsync());

    [HttpGet]
    public IActionResult Them() => View("Form", new LoaiPhongFormVM());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Them(LoaiPhongFormVM vm)
    {
        if (!ModelState.IsValid) return View("Form", vm);
        var kq = await _svc.ThemLoaiAsync(vm);
        if (!kq.ThanhCong) { ModelState.AddModelError(kq.TruongLoi, kq.ThongBao!); return View("Form", vm); }
        TempData["ThanhCong"] = kq.ThongBao;
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Sua(int id)
    {
        var lp = await _svc.LayLoaiAsync(id);
        if (lp == null) return NotFound();
        return View("Form", new LoaiPhongFormVM
        {
            MaLoaiPhong = lp.MaLoaiPhong, TenLoaiPhong = lp.TenLoaiPhong, DienTich = lp.DienTich,
            SoNguoiToiDa = lp.SoNguoiToiDa, GiaThueMacDinh = lp.GiaThueMacDinh, MoTa = lp.MoTa
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Sua(LoaiPhongFormVM vm)
    {
        if (!ModelState.IsValid) return View("Form", vm);
        var kq = await _svc.SuaLoaiAsync(vm);
        if (!kq.ThanhCong) { ModelState.AddModelError(kq.TruongLoi, kq.ThongBao!); return View("Form", vm); }
        TempData["ThanhCong"] = kq.ThongBao;
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = VaiTro.Admin)]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Xoa(int id)
    {
        var kq = await _svc.XoaLoaiAsync(id);
        TempData[kq.ThanhCong ? "ThanhCong" : "Loi"] = kq.ThongBao;
        return RedirectToAction(nameof(Index));
    }
}
