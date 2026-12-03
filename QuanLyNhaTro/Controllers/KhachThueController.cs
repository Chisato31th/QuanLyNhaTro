using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuanLyNhaTro.Helpers;
using QuanLyNhaTro.Models.ViewModels;
using QuanLyNhaTro.Services;

namespace QuanLyNhaTro.Controllers;

public class KhachThueController : Controller
{
    private readonly IKhachThueService _svc;
    public KhachThueController(IKhachThueService svc) => _svc = svc;

    public async Task<IActionResult> Index(string? tuKhoa, string? tinhTrang, int trang = 1)
        => View(await _svc.DanhSachAsync(tuKhoa, tinhTrang, trang));

    public async Task<IActionResult> ChiTiet(int id)
    {
        var vm = await _svc.ChiTietAsync(id);
        return vm == null ? NotFound() : View(vm);
    }

    [HttpGet]
    public IActionResult Them() => View("Form", new KhachThueFormVM());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Them(KhachThueFormVM vm)
    {
        if (!ModelState.IsValid) return View("Form", vm);
        var kq = await _svc.ThemAsync(vm);
        if (!kq.ThanhCong) { ModelState.AddModelError(kq.TruongLoi, kq.ThongBao!); return View("Form", vm); }
        TempData["ThanhCong"] = kq.ThongBao;
        return RedirectToAction(nameof(ChiTiet), new { id = kq.DuLieu!.MaKhachThue });
    }

    /// <summary>Thêm nhanh khách thuê từ modal trên form tạo hợp đồng (AJAX, trả JSON).</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ThemNhanh(KhachThueFormVM vm)
    {
        if (!ModelState.IsValid)
            return Json(new { ok = false, loi = ModelState.Where(x => x.Value!.Errors.Count > 0)
                .ToDictionary(x => x.Key, x => x.Value!.Errors.First().ErrorMessage) });
        var kq = await _svc.ThemAsync(vm);
        if (!kq.ThanhCong)
            return Json(new { ok = false, loi = new Dictionary<string, string> { [kq.TruongLoi] = kq.ThongBao! } });
        var k = kq.DuLieu!;
        return Json(new { ok = true, id = k.MaKhachThue, hoTen = k.HoTen, cccd = k.CCCD, sdt = k.SoDienThoai, thongBao = kq.ThongBao });
    }

    [HttpGet]
    public async Task<IActionResult> Sua(int id)
    {
        var k = await _svc.LayAsync(id);
        if (k == null) return NotFound();
        return View("Form", new KhachThueFormVM
        {
            MaKhachThue = k.MaKhachThue, HoTen = k.HoTen, NgaySinh = k.NgaySinh, GioiTinh = k.GioiTinh, CCCD = k.CCCD,
            SoDienThoai = k.SoDienThoai, Email = k.Email, QueQuan = k.QueQuan, NgheNghiep = k.NgheNghiep, GhiChu = k.GhiChu
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Sua(KhachThueFormVM vm)
    {
        if (!ModelState.IsValid) return View("Form", vm);
        var kq = await _svc.SuaAsync(vm);
        if (!kq.ThanhCong) { ModelState.AddModelError(kq.TruongLoi, kq.ThongBao!); return View("Form", vm); }
        TempData["ThanhCong"] = kq.ThongBao;
        return RedirectToAction(nameof(ChiTiet), new { id = vm.MaKhachThue });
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
