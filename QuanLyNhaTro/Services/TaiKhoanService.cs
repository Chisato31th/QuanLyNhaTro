using Microsoft.EntityFrameworkCore;
using QuanLyNhaTro.Data;
using QuanLyNhaTro.Helpers;
using QuanLyNhaTro.Models.Entities;
using QuanLyNhaTro.Models.ViewModels;

namespace QuanLyNhaTro.Services;

public interface ITaiKhoanService
{
    Task<KetQua<TaiKhoan>> DangNhapAsync(string tenDangNhap, string matKhau);
    Task<bool> ConHoatDongAsync(int maTaiKhoan);
    Task<List<TaiKhoan>> DanhSachAsync();
    Task<TaiKhoan?> LayAsync(int maTaiKhoan);
    Task<KetQua> ThemAsync(TaiKhoanThemVM vm);
    Task<KetQua> KhoaMoAsync(int maTaiKhoan, int maNguoiThucHien);
    Task<KetQua> DatLaiMatKhauAsync(int maTaiKhoan, string matKhauMoi);
    Task<KetQua> DoiMatKhauAsync(int maTaiKhoan, string matKhauCu, string matKhauMoi);
}

public class TaiKhoanService : ITaiKhoanService
{
    private readonly QuanLyNhaTroContext _db;
    public TaiKhoanService(QuanLyNhaTroContext db) => _db = db;

    public async Task<KetQua<TaiKhoan>> DangNhapAsync(string tenDangNhap, string matKhau)
    {
        var tk = await _db.TaiKhoans.AsNoTracking().FirstOrDefaultAsync(x => x.TenDangNhap == tenDangNhap.Trim());
        if (tk == null || !string.Equals(tk.MatKhauHash, MatKhau.Bam(matKhau), StringComparison.OrdinalIgnoreCase))
            return KetQua<TaiKhoan>.Loi("Tên đăng nhập hoặc mật khẩu không đúng.");
        if (!tk.TrangThai)
            return KetQua<TaiKhoan>.Loi("Tài khoản đã bị khóa. Vui lòng liên hệ chủ nhà.");
        return KetQua<TaiKhoan>.Ok(tk);
    }

    public Task<bool> ConHoatDongAsync(int maTaiKhoan)
        => _db.TaiKhoans.AsNoTracking().AnyAsync(x => x.MaTaiKhoan == maTaiKhoan && x.TrangThai);

    public Task<List<TaiKhoan>> DanhSachAsync()
        => _db.TaiKhoans.AsNoTracking().OrderBy(x => x.VaiTro).ThenBy(x => x.TenDangNhap).ToListAsync();

    public Task<TaiKhoan?> LayAsync(int maTaiKhoan)
        => _db.TaiKhoans.AsNoTracking().FirstOrDefaultAsync(x => x.MaTaiKhoan == maTaiKhoan);

    public async Task<KetQua> ThemAsync(TaiKhoanThemVM vm)
    {
        if (!VaiTro.TatCa.Contains(vm.VaiTro)) return KetQua.Loi("Vai trò không hợp lệ.", nameof(vm.VaiTro));
        var ten = vm.TenDangNhap.Trim();
        if (await _db.TaiKhoans.AnyAsync(x => x.TenDangNhap == ten))
            return KetQua.Loi("Tên đăng nhập đã tồn tại.", nameof(vm.TenDangNhap));

        _db.TaiKhoans.Add(new TaiKhoan
        {
            TenDangNhap = ten,
            HoTen = vm.HoTen.Trim(),
            VaiTro = vm.VaiTro,
            MatKhauHash = MatKhau.Bam(vm.MatKhau),
            TrangThai = true,
            NgayTao = DateTime.Now
        });
        await _db.SaveChangesAsync();
        return KetQua.Ok($"Đã thêm tài khoản \"{ten}\".");
    }

    public async Task<KetQua> KhoaMoAsync(int maTaiKhoan, int maNguoiThucHien)
    {
        var tk = await _db.TaiKhoans.FindAsync(maTaiKhoan);
        if (tk == null) return KetQua.Loi("Không tìm thấy tài khoản.");
        if (tk.MaTaiKhoan == maNguoiThucHien) return KetQua.Loi("Bạn không thể tự khóa tài khoản của chính mình.");
        if (tk.TrangThai && tk.VaiTro == VaiTro.Admin
            && await _db.TaiKhoans.CountAsync(x => x.VaiTro == VaiTro.Admin && x.TrangThai) <= 1)
            return KetQua.Loi("Phải còn ít nhất một tài khoản Admin đang hoạt động.");

        tk.TrangThai = !tk.TrangThai;
        await _db.SaveChangesAsync();
        return KetQua.Ok(tk.TrangThai ? $"Đã mở khóa tài khoản \"{tk.TenDangNhap}\"." : $"Đã khóa tài khoản \"{tk.TenDangNhap}\".");
    }

    public async Task<KetQua> DatLaiMatKhauAsync(int maTaiKhoan, string matKhauMoi)
    {
        var tk = await _db.TaiKhoans.FindAsync(maTaiKhoan);
        if (tk == null) return KetQua.Loi("Không tìm thấy tài khoản.");
        tk.MatKhauHash = MatKhau.Bam(matKhauMoi);
        await _db.SaveChangesAsync();
        return KetQua.Ok($"Đã đặt lại mật khẩu cho \"{tk.TenDangNhap}\".");
    }

    public async Task<KetQua> DoiMatKhauAsync(int maTaiKhoan, string matKhauCu, string matKhauMoi)
    {
        var tk = await _db.TaiKhoans.FindAsync(maTaiKhoan);
        if (tk == null) return KetQua.Loi("Không tìm thấy tài khoản.");
        if (!string.Equals(tk.MatKhauHash, MatKhau.Bam(matKhauCu), StringComparison.OrdinalIgnoreCase))
            return KetQua.Loi("Mật khẩu hiện tại không đúng.", "MatKhauCu");
        tk.MatKhauHash = MatKhau.Bam(matKhauMoi);
        await _db.SaveChangesAsync();
        return KetQua.Ok("Đổi mật khẩu thành công.");
    }
}
