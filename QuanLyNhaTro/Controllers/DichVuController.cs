using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuanLyNhaTro.Helpers;
using QuanLyNhaTro.Models.ViewModels;
using QuanLyNhaTro.Services;

namespace QuanLyNhaTro.Controllers;

/// <summary>
/// Dịch vụ &amp; đơn giá. Nhân viên chỉ được xem; mọi thao tác thêm/sửa giá/bật tắt/xóa chỉ dành cho Admin.
/// </summary>
public class DichVuController : Controller
{
    private readonly IDichVuService _svc;
    public DichVuController(IDichVuService svc) => _svc = svc;

    public async Task<IActionResult> Index() => View(await _svc.DanhSachAsync());

    public async Task<IActionResult> LichSuGia(int? maDichVu, int trang = 1) => View(await _svc.LichSuGiaAsync(maDichVu, trang));

    [Authorize(Roles = VaiTro.Admin)]
    [HttpGet]
    public IActionResult Them() => View("Form", new DichVuFormVM());

    [Authorize(Roles = VaiTro.Admin)]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Them(DichVuFormVM vm)
    {
        if (!ModelState.IsValid) return View("Form", vm);
        var kq = await _svc.ThemAsync(vm, User.HoTen());
        if (!kq.ThanhCong) { ModelState.AddModelError(kq.TruongLoi, kq.ThongBao!); return View("Form", vm); }
        TempData["ThanhCong"] = kq.ThongBao;
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = VaiTro.Admin)]
    [HttpGet]
    public async Task<IActionResult> Sua(int id)
    {
        var dv = await _svc.LayAsync(id);
        if (dv == null) return NotFound();
        return View("Form", new DichVuFormVM
        {
            MaDichVu = dv.MaDichVu, MaCode = dv.MaCode, TenDichVu = dv.TenDichVu, DonViTinh = dv.DonViTinh,
            DonGia = dv.DonGia, DonGiaCu = dv.DonGia, CachTinh = dv.CachTinh, DangApDung = dv.DangApDung,
            MoTa = dv.MoTa, LaBatBuoc = DichVuBatBuoc.LaBatBuoc(dv.MaCode)
        });
    }

    [Authorize(Roles = VaiTro.Admin)]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Sua(DichVuFormVM vm)
    {
        if (ModelState.IsValid)
        {
            var kq = await _svc.SuaAsync(vm, User.HoTen());
            if (kq.ThanhCong) { TempData["ThanhCong"] = kq.ThongBao; return RedirectToAction(nameof(Index)); }
            ModelState.AddModelError(kq.TruongLoi, kq.ThongBao!);
        }
        var dv = await _svc.LayAsync(vm.MaDichVu);
        vm.DonGiaCu = dv?.DonGia;
        vm.LaBatBuoc = DichVuBatBuoc.LaBatBuoc(dv?.MaCode);
        return View("Form", vm);
    }

    [Authorize(Roles = VaiTro.Admin)]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> BatTat(int id)
    {
        var kq = await _svc.BatTatAsync(id);
        TempData[kq.ThanhCong ? "ThanhCong" : "Loi"] = kq.ThongBao;
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = VaiTro.Admin)]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Xoa(int id)
    {
        var kq = await _svc.XoaAsync(id);
        TempData[kq.ThanhCong ? "ThanhCong" : "Loi"] = kq.ThongBao;
        return RedirectToAction(nameof(Index));
    }
}
