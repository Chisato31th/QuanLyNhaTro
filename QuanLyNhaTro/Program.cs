using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc.Authorization;
using Microsoft.EntityFrameworkCore;
using QuanLyNhaTro.Data;
using QuanLyNhaTro.Services;

var builder = WebApplication.CreateBuilder(args);

// Dùng InvariantCulture cho model binding (input type="number" gửi dấu chấm thập phân);
// phần hiển thị tiền/ngày tự định dạng theo vi-VN trong Helpers/DinhDang.
CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.InvariantCulture;

builder.Services.AddControllersWithViews(o =>
{
    // Mọi trang đều yêu cầu đăng nhập, trừ action có [AllowAnonymous]
    o.Filters.Add(new AuthorizeFilter());
    // Không tự thêm [Required] tiếng Anh cho thuộc tính string không-null
    o.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;

    // Thông báo lỗi model binding bằng tiếng Việt
    var m = o.ModelBindingMessageProvider;
    m.SetAttemptedValueIsInvalidAccessor((v, f) => $"Giá trị '{v}' không hợp lệ cho trường {f}.");
    m.SetMissingBindRequiredValueAccessor(f => $"Thiếu giá trị cho trường {f}.");
    m.SetMissingKeyOrValueAccessor(() => "Thiếu giá trị.");
    m.SetMissingRequestBodyRequiredValueAccessor(() => "Thiếu dữ liệu gửi lên.");
    m.SetNonPropertyAttemptedValueIsInvalidAccessor(v => $"Giá trị '{v}' không hợp lệ.");
    m.SetNonPropertyUnknownValueIsInvalidAccessor(() => "Giá trị không hợp lệ.");
    m.SetNonPropertyValueMustBeANumberAccessor(() => "Giá trị phải là số.");
    m.SetUnknownValueIsInvalidAccessor(f => $"Giá trị của trường {f} không hợp lệ.");
    m.SetValueIsInvalidAccessor(v => $"Giá trị '{v}' không hợp lệ.");
    m.SetValueMustBeANumberAccessor(f => $"Trường {f} phải là số.");
    m.SetValueMustNotBeNullAccessor(f => $"Vui lòng nhập {f}.");
});

// Không mã hóa ký tự tiếng Việt thành &#x...; trong HTML (dễ đọc mã nguồn trang)
builder.Services.Configure<Microsoft.Extensions.WebEncoders.WebEncoderOptions>(o =>
    o.TextEncoderSettings = new System.Text.Encodings.Web.TextEncoderSettings(System.Text.Unicode.UnicodeRanges.All));

builder.Services.AddDbContext<QuanLyNhaTroContext>(o =>
    o.UseSqlServer(builder.Configuration.GetConnectionString("QuanLyNhaTro")));

// Cookie Authentication (không dùng ASP.NET Identity)
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.LoginPath = "/TaiKhoan/DangNhap";
        o.LogoutPath = "/TaiKhoan/DangXuat";
        o.AccessDeniedPath = "/TaiKhoan/KhongCoQuyen";
        o.ExpireTimeSpan = TimeSpan.FromHours(8);
        o.SlidingExpiration = true;
        o.Cookie.Name = "QuanLyNhaTro.Auth";
        o.Cookie.HttpOnly = true;
        // Tài khoản bị khóa trong lúc đang đăng nhập sẽ bị đăng xuất ở request kế tiếp
        o.Events.OnValidatePrincipal = async ctx =>
        {
            var id = ctx.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
            var svc = ctx.HttpContext.RequestServices.GetRequiredService<ITaiKhoanService>();
            bool conHoatDong;
            try
            {
                conHoatDong = int.TryParse(id, out var ma) && await svc.ConHoatDongAsync(ma);
            }
            catch (Exception ex) when (QuanLyNhaTro.Helpers.LoiCsdl.LaLoiKetNoi(ex))
            {
                return; // mất kết nối CSDL: bỏ qua bước kiểm tra, trang đích sẽ hiện thông báo lỗi kết nối
            }
            if (!conHoatDong)
            {
                ctx.RejectPrincipal();
                await ctx.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            }
        };
    });
builder.Services.AddAuthorization();

// Đăng ký các Service nghiệp vụ
builder.Services.AddScoped<ITaiKhoanService, TaiKhoanService>();
builder.Services.AddScoped<IPhongService, PhongService>();
builder.Services.AddScoped<IDichVuService, DichVuService>();
builder.Services.AddScoped<IKhachThueService, KhachThueService>();
builder.Services.AddScoped<IHopDongService, HopDongService>();
builder.Services.AddScoped<IChiSoService, ChiSoService>();
builder.Services.AddScoped<IHoaDonService, HoaDonService>();
builder.Services.AddScoped<IThanhToanService, ThanhToanService>();
builder.Services.AddScoped<IThongKeService, ThongKeService>();

var app = builder.Build();

// Trang lỗi thân thiện (cả môi trường Development cũng dùng để giao diện thống nhất;
// chi tiết lỗi chỉ hiện khi chạy Development)
app.UseExceptionHandler("/Home/Error");
if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/Home/MaLoi/{0}");

app.UseHttpsRedirection();
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(CultureInfo.InvariantCulture),
    SupportedCultures = new[] { CultureInfo.InvariantCulture },
    SupportedUICultures = new[] { CultureInfo.InvariantCulture }
});
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
