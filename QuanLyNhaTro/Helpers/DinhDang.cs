using System.Globalization;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace QuanLyNhaTro.Helpers;

/// <summary>Định dạng hiển thị theo chuẩn vi-VN.</summary>
public static class DinhDang
{
    public static readonly CultureInfo Vi = CultureInfo.GetCultureInfo("vi-VN");

    /// <summary>3097500 → "3.097.500 ₫"</summary>
    public static string Tien(decimal? soTien) => (soTien ?? 0).ToString("#,##0", Vi) + " ₫";

    /// <summary>Số nguyên có dấu chấm phân cách: 3097500 → "3.097.500"</summary>
    public static string So(decimal? so) => (so ?? 0).ToString("#,##0.##", Vi);

    /// <summary>Ngày dạng dd/MM/yyyy.</summary>
    public static string Ngay(DateTime? ngay) => ngay.HasValue ? ngay.Value.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture) : "";

    public static string NgayGio(DateTime? ngay) => ngay.HasValue ? ngay.Value.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture) : "";

    /// <summary>Kỳ dạng MM/yyyy.</summary>
    public static string Ky(int thang, int nam) => $"{thang:00}/{nam}";

    /// <summary>Phần trăm 1 chữ số thập phân: 0.6667 → "66,7%"</summary>
    public static string PhanTram(double tiLe) => (tiLe * 100).ToString("0.0", Vi) + "%";
}

/// <summary>Băm mật khẩu SHA-256 HEX in hoa (khớp HASHBYTES('SHA2_256', ...) trong SQL).</summary>
public static class MatKhau
{
    public static string Bam(string matKhau) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(matKhau)));
}

/// <summary>Đọc thông tin người đang đăng nhập.</summary>
public static class NguoiDungExtensions
{
    public const string ClaimHoTen = "HoTen";

    public static string HoTen(this ClaimsPrincipal user) => user.FindFirstValue(ClaimHoTen) ?? user.Identity?.Name ?? "";
    public static int MaTaiKhoan(this ClaimsPrincipal user) => int.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;
    public static bool LaAdmin(this ClaimsPrincipal user) => user.IsInRole(VaiTro.Admin);
}

/// <summary>Tiện ích về kỳ (tháng/năm).</summary>
public static class Ky
{
    public static DateTime DauKy(int thang, int nam) => new(nam, thang, 1);
    public static DateTime CuoiKy(int thang, int nam) => new DateTime(nam, thang, 1).AddMonths(1).AddDays(-1);
    public static int SoKy(int thang, int nam) => nam * 12 + thang;
    public static (int thang, int nam) KyTruoc(DateTime ngay) { var d = ngay.AddMonths(-1); return (d.Month, d.Year); }
    public static bool LaTuongLai(int thang, int nam) => SoKy(thang, nam) > SoKy(DateTime.Today.Month, DateTime.Today.Year);
    /// <summary>Hạn thanh toán mặc định: ngày 10 của tháng sau kỳ.</summary>
    public static DateTime HanMacDinh(int thang, int nam) => new DateTime(nam, thang, 10).AddMonths(1);
}
