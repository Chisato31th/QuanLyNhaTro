using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuanLyNhaTro.Helpers;
using QuanLyNhaTro.Models.ViewModels;
using QuanLyNhaTro.Services;

namespace QuanLyNhaTro.Controllers;

public class HoaDonController : Controller
{
    private readonly IHoaDonService _svc;
    private readonly IConfiguration _cfg;
    public HoaDonController(IHoaDonService svc, IConfiguration cfg) { _svc = svc; _cfg = cfg; }

    public async Task<IActionResult> Index([FromQuery] HoaDonLocVM loc) => View(await _svc.DanhSachAsync(loc));

    public async Task<IActionResult> ChiTiet(int id)
    {
        var vm = await _svc.ChiTietAsync(id);
        return vm == null ? NotFound() : View(vm);
    }

    /// <summary>In hóa đơn khổ A5.</summary>
    public async Task<IActionResult> In(int id)
    {
        var vm = await _svc.ChiTietAsync(id);
        if (vm == null) return NotFound();
        ViewBag.NhaTro = _cfg.GetSection("NhaTro");
        return View(vm);
    }

    // ---------- Lập lẻ cho 1 hợp đồng ----------

    [HttpGet]
    public async Task<IActionResult> Tao(int? maHopDong, int? thang, int? nam)
    {
        var (t, n) = Ky.KyTruoc(DateTime.Today);
        var vm = new HoaDonTaoVM { MaHopDong = maHopDong, Thang = thang ?? t, Nam = nam ?? n };
        await NapTaoAsync(vm);
        return View(vm);
    }

    private async Task NapTaoAsync(HoaDonTaoVM vm)
    {
        vm.HopDongs = await _svc.HopDongCoTheLapAsync();
        vm.HanThanhToan ??= Ky.HanMacDinh(vm.Thang, vm.Nam);
        if (vm.MaHopDong.HasValue && vm.Thang is >= 1 and <= 12)
        {
            var kq = await _svc.TinhAsync(vm.MaHopDong.Value, vm.Thang, vm.Nam);
            vm.DuKien = kq.DuLieu;
            vm.Loi = kq.Loi;
            vm.MaHoaDonDaCo = kq.HoaDonDaCo?.MaHoaDon;
        }
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Tao(HoaDonTaoVM vm)
    {
        if (ModelState.IsValid)
        {
            var kq = await _svc.LapAsync(vm);
            if (kq.ThanhCong)
            {
                TempData["ThanhCong"] = kq.ThongBao;
                return RedirectToAction(nameof(ChiTiet), new { id = kq.DuLieu });
            }
            ModelState.AddModelError(kq.TruongLoi, kq.ThongBao!);
        }
        await NapTaoAsync(vm);
        return View(vm);
    }

    // ---------- Lập hàng loạt (có xem trước) ----------

    [HttpGet]
    public async Task<IActionResult> HangLoat(int? thang, int? nam)
    {
        var (t, n) = Ky.KyTruoc(DateTime.Today);
        int th = thang ?? t, na = nam ?? n;
        if (th < 1 || th > 12) th = t;
        return View(await _svc.XemTruocHangLoatAsync(th, na));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> HangLoat(int thang, int nam, List<int> maHopDongs, DateTime? hanThanhToan)
    {
        var kq = await _svc.LapHangLoatAsync(thang, nam, maHopDongs, hanThanhToan);
        TempData[kq.ThanhCong ? "ThanhCong" : "Loi"] = kq.ThongBao;
        return kq.ThanhCong
            ? RedirectToAction(nameof(Index), new { thang, nam })
            : RedirectToAction(nameof(HangLoat), new { thang, nam });
    }

    // ---------- Sửa giảm trừ / hạn / ghi chú ----------

    [HttpGet]
    public async Task<IActionResult> Sua(int id)
    {
        var vm = await _svc.LaySuaAsync(id);
        return vm == null ? NotFound() : View(vm);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Sua(HoaDonSuaVM vm)
    {
        if (ModelState.IsValid)
        {
            var kq = await _svc.SuaAsync(vm);
            if (kq.ThanhCong) { TempData["ThanhCong"] = kq.ThongBao; return RedirectToAction(nameof(ChiTiet), new { id = vm.MaHoaDon }); }
            ModelState.AddModelError(kq.TruongLoi, kq.ThongBao!);
        }
        var goc = await _svc.LaySuaAsync(vm.MaHoaDon);
        if (goc == null) return NotFound();
        vm.SoHoaDon = goc.SoHoaDon; vm.NgayLap = goc.NgayLap; vm.TongCacKhoan = goc.TongCacKhoan;
        return View(vm);
    }

    // ---------- Hủy (Admin) ----------

    [Authorize(Roles = VaiTro.Admin)]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Huy(int id)
    {
        var kq = await _svc.HuyAsync(id, User.HoTen());
        TempData[kq.ThanhCong ? "ThanhCong" : "Loi"] = kq.ThongBao;
        return RedirectToAction(nameof(ChiTiet), new { id });
    }
}
