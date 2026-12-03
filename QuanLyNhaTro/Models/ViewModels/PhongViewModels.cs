using System.ComponentModel.DataAnnotations;
using QuanLyNhaTro.Helpers;
using QuanLyNhaTro.Models.Entities;

namespace QuanLyNhaTro.Models.ViewModels;

// ===================== LOẠI PHÒNG =====================

public class LoaiPhongFormVM
{
    public int MaLoaiPhong { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập tên loại phòng.")]
    [StringLength(100, ErrorMessage = "Tên loại phòng tối đa 100 ký tự.")]
    [Display(Name = "Tên loại phòng")]
    public string TenLoaiPhong { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng nhập diện tích.")]
    [Range(0.1, 9999.9, ErrorMessage = "Diện tích phải lớn hơn 0.")]
    [Display(Name = "Diện tích (m²)")]
    public decimal? DienTich { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập số người tối đa.")]
    [Range(1, 50, ErrorMessage = "Số người tối đa từ 1 đến 50.")]
    [Display(Name = "Số người tối đa")]
    public int? SoNguoiToiDa { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập giá thuê mặc định.")]
    [Range(0, 1_000_000_000, ErrorMessage = "Giá thuê không hợp lệ.")]
    [Display(Name = "Giá thuê mặc định (₫)")]
    public decimal? GiaThueMacDinh { get; set; }

    [StringLength(500, ErrorMessage = "Mô tả tối đa 500 ký tự.")]
    [Display(Name = "Mô tả")]
    public string? MoTa { get; set; }
}

public class LoaiPhongDongVM
{
    public LoaiPhong LoaiPhong { get; set; } = null!;
    public int SoPhong { get; set; }
    public int SoPhongDangThue { get; set; }
}

// ===================== PHÒNG =====================

public class PhongLocVM
{
    public int? Tang { get; set; }
    public int? MaLoaiPhong { get; set; }
    public string? TrangThai { get; set; }
    public decimal? GiaTu { get; set; }
    public decimal? GiaDen { get; set; }
    public string? TuKhoa { get; set; }
    /// <summary>"the" = dạng thẻ, "bang" = dạng bảng.</summary>
    public string CheDo { get; set; } = "the";
    public int Trang { get; set; } = 1;
}

public class PhongIndexVM
{
    public PhongLocVM Loc { get; set; } = new();
    public List<vw_TinhTrangPhong> TatCa { get; set; } = new();
    public DanhSachTrang<vw_TinhTrangPhong> TrangBang { get; set; } = new();
    public List<LoaiPhong> LoaiPhongs { get; set; } = new();
    public List<int> Tangs { get; set; } = new();
}

public class PhongFormVM
{
    public int MaPhong { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập tên phòng.")]
    [StringLength(20, ErrorMessage = "Tên phòng tối đa 20 ký tự.")]
    [Display(Name = "Tên phòng")]
    public string TenPhong { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng chọn loại phòng.")]
    [Display(Name = "Loại phòng")]
    public int? MaLoaiPhong { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập tầng.")]
    [Range(0, 200, ErrorMessage = "Tầng phải từ 0 trở lên.")]
    [Display(Name = "Tầng")]
    public int? Tang { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập giá thuê.")]
    [Range(0, 1_000_000_000, ErrorMessage = "Giá thuê không hợp lệ.")]
    [Display(Name = "Giá thuê (₫/tháng)")]
    public decimal? GiaThue { get; set; }

    /// <summary>Chỉ cho chọn tay Trong / BaoTri. DangThue do hệ thống tự đặt.</summary>
    [Display(Name = "Trạng thái")]
    public string TrangThai { get; set; } = "Trong";

    [StringLength(500, ErrorMessage = "Ghi chú tối đa 500 ký tự.")]
    [Display(Name = "Ghi chú")]
    public string? GhiChu { get; set; }

    /// <summary>Trạng thái đang lưu trong DB (để hiển thị khi phòng đang thuê).</summary>
    public string? TrangThaiHienTai { get; set; }
}

public class PhongChiTietVM
{
    public Phong Phong { get; set; } = null!;
    public HopDong? HopDongHienTai { get; set; }
    public List<HopDong_KhachThue> NguoiDangO { get; set; } = new();
    public List<HopDong> LichSuHopDong { get; set; } = new();
    public List<ChiSoDienNuoc> ChiSos { get; set; } = new();
    public List<HoaDon> HoaDonGanDay { get; set; } = new();
    public bool CoTheXoa { get; set; }
}

// ===================== DỊCH VỤ =====================

public class DichVuFormVM
{
    public int MaDichVu { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập mã dịch vụ.")]
    [RegularExpression(@"^[A-Za-z0-9_]{2,20}$", ErrorMessage = "Mã dịch vụ 2–20 ký tự, chỉ gồm chữ không dấu, số hoặc gạch dưới.")]
    [Display(Name = "Mã dịch vụ")]
    public string MaCode { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng nhập tên dịch vụ.")]
    [StringLength(100, ErrorMessage = "Tên dịch vụ tối đa 100 ký tự.")]
    [Display(Name = "Tên dịch vụ")]
    public string TenDichVu { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng nhập đơn vị tính.")]
    [StringLength(30, ErrorMessage = "Đơn vị tính tối đa 30 ký tự.")]
    [Display(Name = "Đơn vị tính")]
    public string DonViTinh { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng nhập đơn giá.")]
    [Range(0, 1_000_000_000, ErrorMessage = "Đơn giá không hợp lệ.")]
    [Display(Name = "Đơn giá (₫)")]
    public decimal? DonGia { get; set; }

    [Required(ErrorMessage = "Vui lòng chọn cách tính.")]
    [Display(Name = "Cách tính")]
    public string CachTinh { get; set; } = "TheoPhong";

    [Display(Name = "Đang áp dụng")]
    public bool DangApDung { get; set; } = true;

    [StringLength(300, ErrorMessage = "Mô tả tối đa 300 ký tự.")]
    [Display(Name = "Mô tả")]
    public string? MoTa { get; set; }

    [StringLength(300, ErrorMessage = "Ghi chú tối đa 300 ký tự.")]
    [Display(Name = "Lý do thay đổi giá")]
    public string? GhiChuThayDoiGia { get; set; }

    public decimal? DonGiaCu { get; set; }
    public bool LaBatBuoc { get; set; }
}

public class DichVuIndexVM
{
    public List<DichVuDongVM> DichVus { get; set; } = new();
    public List<LoaiPhong> LoaiPhongs { get; set; } = new();
    public List<Phong> Phongs { get; set; } = new();
}

public class DichVuDongVM
{
    public DichVu DichVu { get; set; } = null!;
    public int SoHopDongDangKy { get; set; }
    public bool DaCoTrongHoaDon { get; set; }
}

public class LichSuGiaVM
{
    public int? MaDichVu { get; set; }
    public List<DichVu> DichVus { get; set; } = new();
    public DanhSachTrang<LichSuGiaDichVu> Trang { get; set; } = new();
}
