using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuanLyNhaTro.Helpers;
using QuanLyNhaTro.Models.ViewModels;
using QuanLyNhaTro.Services;

namespace QuanLyNhaTro.Controllers;

/// <summary>Ghi nhận thanh toán và lịch sử thanh toán.</summary>
public class ThanhToanController : Controller
{
    private readonly IThanhToanService _svc;
    public ThanhToanController(IThanhToanService svc) => _svc = svc;

    /// <summary>Lịch sử thanh toán: lọc theo khoảng ngày và phương thức, có tổng tiền đã thu.</summary>
    public async Task<IActionResult> Index([FromQuery] ThanhToanLocVM loc) => View(await _svc.DanhSachAsync(loc));

    public async Task<IActionResult> XuatExcel([FromQuery] ThanhToanLocVM loc)
    {
        var ds = await _svc.TatCaTheoLocAsync(loc);
        var file = Helpers.XuatExcel.Tao("LỊCH SỬ THANH TOÁN",
            new[] { "Ngày thanh toán", "Số hóa đơn", "Kỳ", "Phòng", "Người đại diện", "Số tiền", "Phương thức", "Người thu", "Ghi chú" },
            ds.Select(t => new object?[] { t.NgayThanhToan, t.HoaDon.SoHoaDon, DinhDang.Ky(t.HoaDon.Thang, t.HoaDon.Nam), t.HoaDon.Phong.TenPhong,
                t.HoaDon.HopDong.KhachDaiDien.HoTen, t.SoTien, PhuongThucThanhToan.Nhan(t.PhuongThuc), t.NguoiThu, t.GhiChu }),
            new HashSet<int> { 5 },
            new object?[] { "TỔNG", null, null, null, null, ds.Sum(t => t.SoTien), null, null, null });
        return File(file, Helpers.XuatExcel.ContentType, $"LichSuThanhToan_{DateTime.Now:yyyyMMddHHmm}.xlsx");
    }

    /// <summary>Trang thu tiền cho một hóa đơn (mở từ trang Công nợ).</summary>
    [HttpGet]
    public async Task<IActionResult> ThuTien(int maHoaDon, string? returnUrl)
    {
        var h = await _svc.LayHoaDonAsync(maHoaDon);
        if (h == null) return NotFound();
        var vm = new ThuTienVM { HoaDon = h };
        vm.Form = new ThanhToanFormVM { MaHoaDon = maHoaDon, SoTien = vm.ConNo, NgayThanhToan = DateTime.Today, PhuongThuc = PhuongThucThanhToan.TienMat, ReturnUrl = returnUrl };
        return View(vm);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ThuTien([Bind(Prefix = "")] ThanhToanFormVM form)
    {
        if (ModelState.IsValid)
        {
            var kq = await _svc.GhiNhanAsync(form, User.HoTen());
            if (kq.ThanhCong)
            {
                TempData["ThanhCong"] = kq.ThongBao;
                if (!string.IsNullOrEmpty(form.ReturnUrl) && Url.IsLocalUrl(form.ReturnUrl)) return Redirect(form.ReturnUrl);
                return RedirectToAction("ChiTiet", "HoaDon", new { id = form.MaHoaDon });
            }
            ModelState.AddModelError(kq.TruongLoi, kq.ThongBao!);
        }
        var h = await _svc.LayHoaDonAsync(form.MaHoaDon);
        if (h == null) return NotFound();
        return View(new ThuTienVM { HoaDon = h, Form = form });
    }

    /// <summary>Xóa phiếu thu nhập nhầm (Admin) – tính lại số đã thu và trạng thái hóa đơn.</summary>
    [Authorize(Roles = VaiTro.Admin)]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Xoa(int id, string? returnUrl)
    {
        var kq = await _svc.XoaAsync(id);
        TempData[kq.ThanhCong ? "ThanhCong" : "Loi"] = kq.ThongBao;
        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)) return Redirect(returnUrl);
        return kq.ThanhCong ? RedirectToAction("ChiTiet", "HoaDon", new { id = kq.DuLieu }) : RedirectToAction(nameof(Index));
    }
}
