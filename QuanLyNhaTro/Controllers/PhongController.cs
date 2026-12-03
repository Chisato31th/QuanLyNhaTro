using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuanLyNhaTro.Helpers;
using QuanLyNhaTro.Models.ViewModels;
using QuanLyNhaTro.Services;

namespace QuanLyNhaTro.Controllers;

public class PhongController : Controller
{
    private readonly IPhongService _svc;
    public PhongController(IPhongService svc) => _svc = svc;

    public async Task<IActionResult> Index([FromQuery] PhongLocVM loc)
    {
        if (loc.CheDo != "bang") loc.CheDo = "the";
        return View(await _svc.DanhSachAsync(loc));
    }

    public async Task<IActionResult> ChiTiet(int id)
    {
        var vm = await _svc.ChiTietAsync(id);
        return vm == null ? NotFound() : View(vm);
    }

    private async Task NapDanhMucAsync() => ViewBag.LoaiPhongs = await _svc.TatCaLoaiAsync();

    [HttpGet]
    public async Task<IActionResult> Them()
    {
        await NapDanhMucAsync();
        return View("Form", new PhongFormVM { TrangThai = TrangThaiPhong.Trong });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Them(PhongFormVM vm)
    {
        if (ModelState.IsValid)
        {
            var kq = await _svc.ThemAsync(vm);
            if (kq.ThanhCong)
            {
                TempData["ThanhCong"] = kq.ThongBao;
                return RedirectToAction(nameof(ChiTiet), new { id = kq.DuLieu });
            }
            ModelState.AddModelError(kq.TruongLoi, kq.ThongBao!);
        }
        await NapDanhMucAsync();
        return View("Form", vm);
    }

    [HttpGet]
    public async Task<IActionResult> Sua(int id)
    {
        var p = await _svc.LayAsync(id);
        if (p == null) return NotFound();
        await NapDanhMucAsync();
        return View("Form", new PhongFormVM
        {
            MaPhong = p.MaPhong, TenPhong = p.TenPhong, MaLoaiPhong = p.MaLoaiPhong, Tang = p.Tang,
            GiaThue = p.GiaThue, TrangThai = p.TrangThai, GhiChu = p.GhiChu, TrangThaiHienTai = p.TrangThai
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Sua(PhongFormVM vm)
    {
        if (ModelState.IsValid)
        {
            var kq = await _svc.SuaAsync(vm);
            if (kq.ThanhCong)
            {
                TempData["ThanhCong"] = kq.ThongBao;
                return RedirectToAction(nameof(ChiTiet), new { id = vm.MaPhong });
            }
            ModelState.AddModelError(kq.TruongLoi, kq.ThongBao!);
        }
        await NapDanhMucAsync();
        vm.TrangThaiHienTai = (await _svc.LayAsync(vm.MaPhong))?.TrangThai;
        return View("Form", vm);
    }

    [Authorize(Roles = VaiTro.Admin)]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Xoa(int id)
    {
        var kq = await _svc.XoaAsync(id);
        TempData[kq.ThanhCong ? "ThanhCong" : "Loi"] = kq.ThongBao;
        return kq.ThanhCong ? RedirectToAction(nameof(Index)) : RedirectToAction(nameof(ChiTiet), new { id });
    }
}
