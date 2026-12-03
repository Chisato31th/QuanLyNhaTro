using Microsoft.AspNetCore.Mvc;
using QuanLyNhaTro.Helpers;
using QuanLyNhaTro.Models.ViewModels;
using QuanLyNhaTro.Services;

namespace QuanLyNhaTro.Controllers;

public class ChiSoController : Controller
{
    private readonly IChiSoService _svc;
    public ChiSoController(IChiSoService svc) => _svc = svc;

    /// <summary>Màn hình ghi chỉ số theo kỳ. Mặc định là kỳ của tháng trước (chỉ số chốt đầu tháng sau).</summary>
    public async Task<IActionResult> Index(int? thang, int? nam)
    {
        var (t, n) = Ky.KyTruoc(DateTime.Today);
        thang ??= t; nam ??= n;
        if (thang < 1 || thang > 12 || nam < 2000 || nam > 2100)
        {
            TempData["Loi"] = "Kỳ không hợp lệ.";
            return RedirectToAction(nameof(Index));
        }
        return View(await _svc.BangGhiAsync(thang.Value, nam.Value));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Luu(ChiSoLuuVM vm)
    {
        var (kq, bang, canhBao) = await _svc.LuuAsync(vm, User.HoTen());
        if (!kq.ThanhCong)
        {
            TempData["Loi"] = kq.ThongBao;
            return View("Index", bang);
        }
        TempData["ThanhCong"] = kq.ThongBao;
        if (canhBao.Count > 0)
            TempData["CanhBao"] = "Tiêu thụ bất thường (lớn hơn 2 lần trung bình 3 kỳ trước) – vui lòng kiểm tra lại:\n• " + string.Join("\n• ", canhBao);
        return RedirectToAction(nameof(Index), new { thang = vm.Thang, nam = vm.Nam });
    }

    public async Task<IActionResult> LichSu(int? maPhong) => View(await _svc.LichSuAsync(maPhong));
}
