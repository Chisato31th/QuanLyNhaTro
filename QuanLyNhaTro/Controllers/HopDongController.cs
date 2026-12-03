using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuanLyNhaTro.Helpers;
using QuanLyNhaTro.Models.ViewModels;
using QuanLyNhaTro.Services;

namespace QuanLyNhaTro.Controllers;

public class HopDongController : Controller
{
    private readonly IHopDongService _svc;
    private readonly IConfiguration _cfg;
    public HopDongController(IHopDongService svc, IConfiguration cfg) { _svc = svc; _cfg = cfg; }

    public async Task<IActionResult> Index(string? trangThai, string? tuKhoa, int trang = 1)
        => View(await _svc.DanhSachAsync(trangThai, tuKhoa, trang));

    public async Task<IActionResult> ChiTiet(int id)
    {
        var vm = await _svc.ChiTietAsync(id);
        return vm == null ? NotFound() : View(vm);
    }

    /// <summary>Trang in hợp đồng (bố cục đơn giản).</summary>
    public async Task<IActionResult> In(int id)
    {
        var hd = await _svc.LayDayDuAsync(id);
        if (hd == null) return NotFound();
        ViewBag.NhaTro = _cfg.GetSection("NhaTro");
        return View(hd);
    }

    // ---------- Tạo hợp đồng ----------

    [HttpGet]
    public async Task<IActionResult> Tao(int? maPhong) => View(await _svc.ChuanBiTaoAsync(maPhong));

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Tao(HopDongTaoVM vm)
    {
        if (ModelState.IsValid)
        {
            var kq = await _svc.TaoAsync(vm);
            if (kq.ThanhCong)
            {
                TempData["ThanhCong"] = kq.ThongBao;
                return RedirectToAction(nameof(ChiTiet), new { id = kq.DuLieu });
            }
            ModelState.AddModelError(kq.TruongLoi, kq.ThongBao!);
        }
        await _svc.NapDanhMucTaoAsync(vm);
        return View(vm);
    }

    // ---------- Người ở ----------

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ThemNguoi(int maHopDong, int maKhachThue, DateTime? ngayVao)
    {
        var kq = await _svc.ThemNguoiAsync(maHopDong, maKhachThue, ngayVao);
        TempData[kq.ThanhCong ? "ThanhCong" : "Loi"] = kq.ThongBao;
        return RedirectToAction(nameof(ChiTiet), new { id = maHopDong });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> GhiNgayRa(int maHopDong, int maKhachThue, DateTime? ngayRa)
    {
        var kq = await _svc.GhiNgayRaAsync(maHopDong, maKhachThue, ngayRa);
        TempData[kq.ThanhCong ? "ThanhCong" : "Loi"] = kq.ThongBao;
        return RedirectToAction(nameof(ChiTiet), new { id = maHopDong });
    }

    // ---------- Dịch vụ đăng ký ----------

    [HttpGet]
    public async Task<IActionResult> DichVu(int id)
    {
        var vm = await _svc.LayDichVuAsync(id);
        return vm == null ? NotFound() : View(vm);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DichVu(HopDongDichVuVM vm)
    {
        if (!ModelState.IsValid)
        {
            TempData["Loi"] = "Số lượng dịch vụ không hợp lệ.";
            return RedirectToAction(nameof(DichVu), new { id = vm.MaHopDong });
        }
        var kq = await _svc.CapNhatDichVuAsync(vm);
        TempData[kq.ThanhCong ? "ThanhCong" : "Loi"] = kq.ThongBao;
        return kq.ThanhCong ? RedirectToAction(nameof(ChiTiet), new { id = vm.MaHopDong }) : RedirectToAction(nameof(DichVu), new { id = vm.MaHopDong });
    }

    // ---------- Gia hạn ----------

    [HttpGet]
    public async Task<IActionResult> GiaHan(int id)
    {
        var vm = await _svc.ChuanBiGiaHanAsync(id);
        return vm == null ? NotFound() : View(vm);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> GiaHan(GiaHanVM vm)
    {
        if (ModelState.IsValid)
        {
            var kq = await _svc.GiaHanAsync(vm, User.HoTen());
            if (kq.ThanhCong) { TempData["ThanhCong"] = kq.ThongBao; return RedirectToAction(nameof(ChiTiet), new { id = vm.MaHopDong }); }
            ModelState.AddModelError(kq.TruongLoi, kq.ThongBao!);
        }
        return View(vm);
    }

    // ---------- Kết thúc / trả phòng ----------

    [HttpGet]
    public async Task<IActionResult> KetThuc(int id, DateTime? ngayTraPhong)
    {
        var vm = await _svc.ChuanBiKetThucAsync(id, ngayTraPhong);
        return vm == null ? NotFound() : View(vm);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> KetThuc(KetThucVM vm)
    {
        if (ModelState.IsValid)
        {
            var kq = await _svc.KetThucAsync(vm, User.HoTen());
            if (kq.ThanhCong) { TempData["ThanhCong"] = kq.ThongBao; return RedirectToAction(nameof(ChiTiet), new { id = vm.MaHopDong }); }
            ModelState.AddModelError(kq.TruongLoi, kq.ThongBao!);
        }
        var lai = await _svc.ChuanBiKetThucAsync(vm.MaHopDong, vm.NgayTraPhong);
        if (lai == null) return NotFound();
        lai.GhiChu = vm.GhiChu;
        return View(lai);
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
