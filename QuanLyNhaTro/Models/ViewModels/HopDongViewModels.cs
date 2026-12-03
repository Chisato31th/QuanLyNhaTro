using System.ComponentModel.DataAnnotations;
using QuanLyNhaTro.Helpers;
using QuanLyNhaTro.Models.Entities;

namespace QuanLyNhaTro.Models.ViewModels;

// ===================== KHÁCH THUÊ =====================

public class KhachThueFormVM
{
    public int MaKhachThue { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập họ tên.")]
    [StringLength(100, ErrorMessage = "Họ tên tối đa 100 ký tự.")]
    [Display(Name = "Họ tên")]
    public string HoTen { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng nhập ngày sinh.")]
    [DataType(DataType.Date)]
    [Display(Name = "Ngày sinh")]
    public DateTime? NgaySinh { get; set; }

    [Display(Name = "Giới tính")]
    public string? GioiTinh { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập số CCCD.")]
    [RegularExpression(@"^\d{12}$", ErrorMessage = "CCCD phải gồm đúng 12 chữ số.")]
    [Display(Name = "Số CCCD")]
    public string CCCD { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng nhập số điện thoại.")]
    [RegularExpression(@"^0\d{9}$", ErrorMessage = "Số điện thoại gồm 10 chữ số và bắt đầu bằng 0.")]
    [Display(Name = "Số điện thoại")]
    public string SoDienThoai { get; set; } = "";

    [EmailAddress(ErrorMessage = "Email không đúng định dạng.")]
    [StringLength(100, ErrorMessage = "Email tối đa 100 ký tự.")]
    [Display(Name = "Email")]
    public string? Email { get; set; }

    [StringLength(200, ErrorMessage = "Quê quán tối đa 200 ký tự.")]
    [Display(Name = "Quê quán")]
    public string? QueQuan { get; set; }

    [StringLength(100, ErrorMessage = "Nghề nghiệp tối đa 100 ký tự.")]
    [Display(Name = "Nghề nghiệp")]
    public string? NgheNghiep { get; set; }

    [StringLength(500, ErrorMessage = "Ghi chú tối đa 500 ký tự.")]
    [Display(Name = "Ghi chú")]
    public string? GhiChu { get; set; }
}

public class KhachThueDongVM
{
    public KhachThue Khach { get; set; } = null!;
    public string? PhongDangThue { get; set; }
    public int? MaHopDongDangThue { get; set; }
    public int SoLanThue { get; set; }
}

public class KhachThueIndexVM
{
    public string? TuKhoa { get; set; }
    /// <summary>"dangThue" | "daTraPhong" | rỗng</summary>
    public string? TinhTrang { get; set; }
    public DanhSachTrang<KhachThueDongVM> Trang { get; set; } = new();
}

public class KhachThueChiTietVM
{
    public KhachThue Khach { get; set; } = null!;
    public List<HopDong_KhachThue> LichSuThue { get; set; } = new();
    public decimal TongDaTra { get; set; }
    public decimal ConNo { get; set; }
    public bool CoTheXoa { get; set; }
}

// ===================== HỢP ĐỒNG =====================

public class HopDongIndexVM
{
    public string? TrangThai { get; set; }
    public string? TuKhoa { get; set; }
    public DanhSachTrang<HopDong> Trang { get; set; } = new();
}

public class DichVuDangKyVM
{
    public int MaDichVu { get; set; }
    public string TenDichVu { get; set; } = "";
    public string CachTinh { get; set; } = "";
    public string DonViTinh { get; set; } = "";
    public decimal DonGia { get; set; }
    public bool DangApDung { get; set; } = true;
    public bool Chon { get; set; }
    [Range(1, 100, ErrorMessage = "Số lượng phải từ 1 đến 100.")]
    public int SoLuong { get; set; } = 1;
}

public class PhongChonVM
{
    public int MaPhong { get; set; }
    public string TenPhong { get; set; } = "";
    public string TenLoaiPhong { get; set; } = "";
    public decimal GiaThue { get; set; }
    public int SoNguoiToiDa { get; set; }
    public int ChiSoDien { get; set; }
    public int ChiSoNuoc { get; set; }
}

public class HopDongTaoVM
{
    [Required(ErrorMessage = "Vui lòng chọn phòng.")]
    [Display(Name = "Phòng")]
    public int? MaPhong { get; set; }

    [Required(ErrorMessage = "Vui lòng chọn người đại diện.")]
    [Display(Name = "Người đại diện")]
    public int? MaKhachDaiDien { get; set; }

    [Display(Name = "Người ở cùng")]
    public List<int> NguoiOCung { get; set; } = new();

    [Required(ErrorMessage = "Vui lòng nhập ngày lập.")]
    [DataType(DataType.Date)]
    [Display(Name = "Ngày lập")]
    public DateTime? NgayLap { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập ngày bắt đầu.")]
    [DataType(DataType.Date)]
    [Display(Name = "Ngày bắt đầu")]
    public DateTime? NgayBatDau { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập ngày kết thúc.")]
    [DataType(DataType.Date)]
    [Display(Name = "Ngày kết thúc")]
    public DateTime? NgayKetThuc { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập giá thuê.")]
    [Range(0, 1_000_000_000, ErrorMessage = "Giá thuê không hợp lệ.")]
    [Display(Name = "Giá thuê (₫/tháng)")]
    public decimal? GiaThue { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập tiền cọc.")]
    [Range(0, 1_000_000_000, ErrorMessage = "Tiền cọc không hợp lệ.")]
    [Display(Name = "Tiền cọc (₫)")]
    public decimal? TienCoc { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập chỉ số điện ban đầu.")]
    [Range(0, int.MaxValue, ErrorMessage = "Chỉ số không được âm.")]
    [Display(Name = "Chỉ số điện ban đầu")]
    public int? ChiSoDienBanDau { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập chỉ số nước ban đầu.")]
    [Range(0, int.MaxValue, ErrorMessage = "Chỉ số không được âm.")]
    [Display(Name = "Chỉ số nước ban đầu")]
    public int? ChiSoNuocBanDau { get; set; }

    [StringLength(500, ErrorMessage = "Ghi chú tối đa 500 ký tự.")]
    [Display(Name = "Ghi chú")]
    public string? GhiChu { get; set; }

    public List<DichVuDangKyVM> DichVus { get; set; } = new();

    // Danh mục hiển thị
    public List<PhongChonVM> PhongTrongs { get; set; } = new();
    public List<KhachThue> KhachRanhs { get; set; } = new();
}

public class HopDongChiTietVM
{
    public HopDong HopDong { get; set; } = null!;
    public List<HopDong_KhachThue> NguoiO { get; set; } = new();
    public List<HoaDon> HoaDons { get; set; } = new();
    public decimal TongPhaiThu { get; set; }
    public decimal TongDaThu { get; set; }
    public decimal TongConNo { get; set; }
    public List<KhachThue> KhachRanhs { get; set; } = new();
    public int SoNguoiDangO { get; set; }
    public bool CoTheHuy { get; set; }
    public decimal TongTienDichVuThang { get; set; }
}

public class HopDongDichVuVM
{
    public int MaHopDong { get; set; }
    public string SoHopDong { get; set; } = "";
    public string TenPhong { get; set; } = "";
    public int SoNguoiO { get; set; }
    public List<DichVuDangKyVM> DichVus { get; set; } = new();
}

public class GiaHanVM
{
    public int MaHopDong { get; set; }
    public string SoHopDong { get; set; } = "";
    public string TenPhong { get; set; } = "";
    public DateTime NgayKetThucCu { get; set; }
    public decimal GiaThueCu { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập ngày kết thúc mới.")]
    [DataType(DataType.Date)]
    [Display(Name = "Ngày kết thúc mới")]
    public DateTime? NgayKetThucMoi { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập giá thuê.")]
    [Range(0, 1_000_000_000, ErrorMessage = "Giá thuê không hợp lệ.")]
    [Display(Name = "Giá thuê áp dụng (₫/tháng)")]
    public decimal? GiaThueMoi { get; set; }

    [StringLength(200, ErrorMessage = "Ghi chú tối đa 200 ký tự.")]
    [Display(Name = "Ghi chú gia hạn")]
    public string? GhiChu { get; set; }
}

public class CanhBaoVM
{
    public string NoiDung { get; set; } = "";
    public string? Link { get; set; }
    public string? NhanLink { get; set; }
}

public class KetThucVM
{
    public int MaHopDong { get; set; }
    public string SoHopDong { get; set; } = "";
    public string TenPhong { get; set; } = "";
    public string NguoiDaiDien { get; set; } = "";
    public DateTime NgayBatDau { get; set; }
    public DateTime NgayKetThuc { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập ngày trả phòng.")]
    [DataType(DataType.Date)]
    [Display(Name = "Ngày trả phòng")]
    public DateTime? NgayTraPhong { get; set; }

    [StringLength(200, ErrorMessage = "Ghi chú tối đa 200 ký tự.")]
    [Display(Name = "Ghi chú thêm")]
    public string? GhiChu { get; set; }

    public decimal TienCoc { get; set; }
    public decimal CongNo { get; set; }
    public decimal HoanCocDuKien => TienCoc - CongNo;
    public List<CanhBaoVM> CanhBaos { get; set; } = new();
    public List<HoaDon> HoaDonNo { get; set; } = new();
}
