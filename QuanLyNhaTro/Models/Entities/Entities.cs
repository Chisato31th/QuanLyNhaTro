// Các entity khớp 100% tên bảng / tên cột trong Database/QuanLyNhaTro.sql (Database-First).
// Cột kiểu DATE được ánh xạ sang DateTime (cấu hình HasColumnType("date") trong DbContext).
namespace QuanLyNhaTro.Models.Entities;

/// <summary>Bảng TaiKhoan – tài khoản đăng nhập (chủ nhà / nhân viên).</summary>
public class TaiKhoan
{
    public int MaTaiKhoan { get; set; }
    public string TenDangNhap { get; set; } = null!;
    public string MatKhauHash { get; set; } = null!;
    public string HoTen { get; set; } = null!;
    public string VaiTro { get; set; } = null!;
    public bool TrangThai { get; set; }
    public DateTime NgayTao { get; set; }
}

/// <summary>Bảng LoaiPhong.</summary>
public class LoaiPhong
{
    public int MaLoaiPhong { get; set; }
    public string TenLoaiPhong { get; set; } = null!;
    public decimal DienTich { get; set; }
    public int SoNguoiToiDa { get; set; }
    public decimal GiaThueMacDinh { get; set; }
    public string? MoTa { get; set; }

    public ICollection<Phong> Phongs { get; set; } = new List<Phong>();
}

/// <summary>Bảng Phong.</summary>
public class Phong
{
    public int MaPhong { get; set; }
    public string TenPhong { get; set; } = null!;
    public int MaLoaiPhong { get; set; }
    public int Tang { get; set; }
    public decimal GiaThue { get; set; }
    public string TrangThai { get; set; } = null!;
    public string? GhiChu { get; set; }

    public LoaiPhong LoaiPhong { get; set; } = null!;
    public ICollection<HopDong> HopDongs { get; set; } = new List<HopDong>();
    public ICollection<ChiSoDienNuoc> ChiSoDienNuocs { get; set; } = new List<ChiSoDienNuoc>();
    public ICollection<HoaDon> HoaDons { get; set; } = new List<HoaDon>();
}

/// <summary>Bảng KhachThue.</summary>
public class KhachThue
{
    public int MaKhachThue { get; set; }
    public string HoTen { get; set; } = null!;
    public DateTime? NgaySinh { get; set; }
    public string? GioiTinh { get; set; }
    public string CCCD { get; set; } = null!;
    public string SoDienThoai { get; set; } = null!;
    public string? Email { get; set; }
    public string? QueQuan { get; set; }
    public string? NgheNghiep { get; set; }
    public string? GhiChu { get; set; }
    public DateTime NgayTao { get; set; }

    public ICollection<HopDong_KhachThue> HopDong_KhachThues { get; set; } = new List<HopDong_KhachThue>();
    public ICollection<HopDong> HopDongDaiDiens { get; set; } = new List<HopDong>();
}

/// <summary>Bảng HopDong – hợp đồng thuê phòng.</summary>
public class HopDong
{
    public int MaHopDong { get; set; }
    public string SoHopDong { get; set; } = null!;
    public int MaPhong { get; set; }
    public int MaKhachDaiDien { get; set; }
    public DateTime NgayLap { get; set; }
    public DateTime NgayBatDau { get; set; }
    public DateTime NgayKetThuc { get; set; }
    public decimal GiaThue { get; set; }
    public decimal TienCoc { get; set; }
    public int SoNguoiO { get; set; }
    public int ChiSoDienBanDau { get; set; }
    public int ChiSoNuocBanDau { get; set; }
    public string TrangThai { get; set; } = null!;
    public DateTime? NgayTraPhong { get; set; }
    public string? GhiChu { get; set; }

    public Phong Phong { get; set; } = null!;
    public KhachThue KhachDaiDien { get; set; } = null!;
    public ICollection<HopDong_KhachThue> HopDong_KhachThues { get; set; } = new List<HopDong_KhachThue>();
    public ICollection<HopDong_DichVu> HopDong_DichVus { get; set; } = new List<HopDong_DichVu>();
    public ICollection<HoaDon> HoaDons { get; set; } = new List<HoaDon>();
}

/// <summary>Bảng HopDong_KhachThue – người ở theo hợp đồng (khóa kép).</summary>
public class HopDong_KhachThue
{
    public int MaHopDong { get; set; }
    public int MaKhachThue { get; set; }
    public bool LaNguoiDaiDien { get; set; }
    public DateTime NgayVao { get; set; }
    public DateTime? NgayRa { get; set; }

    public HopDong HopDong { get; set; } = null!;
    public KhachThue KhachThue { get; set; } = null!;
}

/// <summary>Bảng DichVu – dịch vụ và đơn giá.</summary>
public class DichVu
{
    public int MaDichVu { get; set; }
    public string MaCode { get; set; } = null!;
    public string TenDichVu { get; set; } = null!;
    public string DonViTinh { get; set; } = null!;
    public decimal DonGia { get; set; }
    public string CachTinh { get; set; } = null!;
    public bool DangApDung { get; set; }
    public string? MoTa { get; set; }

    public ICollection<LichSuGiaDichVu> LichSuGiaDichVus { get; set; } = new List<LichSuGiaDichVu>();
    public ICollection<HopDong_DichVu> HopDong_DichVus { get; set; } = new List<HopDong_DichVu>();
    public ICollection<ChiTietHoaDon> ChiTietHoaDons { get; set; } = new List<ChiTietHoaDon>();
}

/// <summary>Bảng LichSuGiaDichVu – lịch sử thay đổi đơn giá.</summary>
public class LichSuGiaDichVu
{
    public int MaLichSu { get; set; }
    public int MaDichVu { get; set; }
    public decimal GiaCu { get; set; }
    public decimal GiaMoi { get; set; }
    public DateTime NgayApDung { get; set; }
    public string? NguoiCapNhat { get; set; }
    public string? GhiChu { get; set; }

    public DichVu DichVu { get; set; } = null!;
}

/// <summary>Bảng HopDong_DichVu – dịch vụ hợp đồng đăng ký (khóa kép).</summary>
public class HopDong_DichVu
{
    public int MaHopDong { get; set; }
    public int MaDichVu { get; set; }
    public int SoLuong { get; set; }

    public HopDong HopDong { get; set; } = null!;
    public DichVu DichVu { get; set; } = null!;
}

/// <summary>Bảng ChiSoDienNuoc – chỉ số điện nước theo kỳ.</summary>
public class ChiSoDienNuoc
{
    public int MaChiSo { get; set; }
    public int MaPhong { get; set; }
    public int Thang { get; set; }
    public int Nam { get; set; }
    public int ChiSoDienCu { get; set; }
    public int ChiSoDienMoi { get; set; }
    public int ChiSoNuocCu { get; set; }
    public int ChiSoNuocMoi { get; set; }
    public DateTime NgayGhi { get; set; }
    public string? NguoiGhi { get; set; }
    public string? GhiChu { get; set; }

    public Phong Phong { get; set; } = null!;
}

/// <summary>Bảng HoaDon – hóa đơn tiền phòng hằng tháng.</summary>
public class HoaDon
{
    public int MaHoaDon { get; set; }
    public string SoHoaDon { get; set; } = null!;
    public int MaHopDong { get; set; }
    public int MaPhong { get; set; }
    public int Thang { get; set; }
    public int Nam { get; set; }
    public DateTime NgayLap { get; set; }
    public DateTime HanThanhToan { get; set; }
    public decimal TienPhong { get; set; }
    public decimal TienDien { get; set; }
    public decimal TienNuoc { get; set; }
    public decimal TienDichVu { get; set; }
    public decimal GiamTru { get; set; }
    public decimal TongTien { get; set; }
    public decimal DaThanhToan { get; set; }
    public string TrangThai { get; set; } = null!;
    public string? GhiChu { get; set; }

    public HopDong HopDong { get; set; } = null!;
    public Phong Phong { get; set; } = null!;
    public ICollection<ChiTietHoaDon> ChiTietHoaDons { get; set; } = new List<ChiTietHoaDon>();
    public ICollection<ThanhToan> ThanhToans { get; set; } = new List<ThanhToan>();
}

/// <summary>Bảng ChiTietHoaDon – đơn giá được "chụp" lại tại thời điểm lập.</summary>
public class ChiTietHoaDon
{
    public int MaChiTiet { get; set; }
    public int MaHoaDon { get; set; }
    public string LoaiKhoan { get; set; } = null!;
    public int? MaDichVu { get; set; }
    public string NoiDung { get; set; } = null!;
    public int SoLuong { get; set; }
    public decimal DonGia { get; set; }
    public decimal ThanhTien { get; set; }

    public HoaDon HoaDon { get; set; } = null!;
    public DichVu? DichVu { get; set; }
}

/// <summary>Bảng ThanhToan – phiếu thu.</summary>
public class ThanhToan
{
    public int MaThanhToan { get; set; }
    public int MaHoaDon { get; set; }
    public DateTime NgayThanhToan { get; set; }
    public decimal SoTien { get; set; }
    public string PhuongThuc { get; set; } = null!;
    public string? NguoiThu { get; set; }
    public string? GhiChu { get; set; }

    public HoaDon HoaDon { get; set; } = null!;
}

// ===================== VIEW (keyless) =====================

/// <summary>View vw_TinhTrangPhong – tình trạng hiện tại từng phòng.</summary>
public class vw_TinhTrangPhong
{
    public int MaPhong { get; set; }
    public string TenPhong { get; set; } = null!;
    public int Tang { get; set; }
    public int MaLoaiPhong { get; set; }
    public string TenLoaiPhong { get; set; } = null!;
    public decimal DienTich { get; set; }
    public int SoNguoiToiDa { get; set; }
    public decimal GiaThue { get; set; }
    public string TrangThai { get; set; } = null!;
    public int? MaHopDong { get; set; }
    public string? SoHopDong { get; set; }
    public string? NguoiDaiDien { get; set; }
    public string? SoDienThoai { get; set; }
    public int? SoNguoiO { get; set; }
    public DateTime? NgayBatDau { get; set; }
    public DateTime? NgayKetThuc { get; set; }
}

/// <summary>View vw_CongNo – hóa đơn chưa thanh toán đủ.</summary>
public class vw_CongNo
{
    public int MaHoaDon { get; set; }
    public string SoHoaDon { get; set; } = null!;
    public int Thang { get; set; }
    public int Nam { get; set; }
    public int MaPhong { get; set; }
    public string TenPhong { get; set; } = null!;
    public int MaHopDong { get; set; }
    public string SoHopDong { get; set; } = null!;
    public int MaKhachThue { get; set; }
    public string NguoiDaiDien { get; set; } = null!;
    public string SoDienThoai { get; set; } = null!;
    public decimal TongTien { get; set; }
    public decimal DaThanhToan { get; set; }
    public decimal ConNo { get; set; }
    public DateTime HanThanhToan { get; set; }
    public int SoNgayQuaHan { get; set; }
}

/// <summary>View vw_DoanhThuThang – doanh thu phát sinh theo kỳ hóa đơn.</summary>
public class vw_DoanhThuThang
{
    public int Nam { get; set; }
    public int Thang { get; set; }
    public int SoHoaDon { get; set; }
    public decimal TienPhong { get; set; }
    public decimal TienDien { get; set; }
    public decimal TienNuoc { get; set; }
    public decimal TienDichVu { get; set; }
    public decimal GiamTru { get; set; }
    public decimal TongPhaiThu { get; set; }
    public decimal DaThu { get; set; }
    public decimal ConNo { get; set; }
}
