using System.ComponentModel.DataAnnotations;
using QuanLyNhaTro.Helpers;
using QuanLyNhaTro.Models.Entities;

namespace QuanLyNhaTro.Models.ViewModels;

/// <summary>Hóa đơn tính thử (chưa lưu) cho một hợp đồng + kỳ.</summary>
public class HoaDonDuKienVM
{
    public int MaHopDong { get; set; }
    public string SoHopDong { get; set; } = "";
    public int MaPhong { get; set; }
    public string TenPhong { get; set; } = "";
    public string NguoiDaiDien { get; set; } = "";
    public int Thang { get; set; }
    public int Nam { get; set; }
    public List<ChiTietHoaDon> Dongs { get; set; } = new();
    public decimal TienPhong => Dongs.Where(d => d.LoaiKhoan == LoaiKhoan.PHONG).Sum(d => d.ThanhTien);
    public decimal TienDien => Dongs.Where(d => d.LoaiKhoan == LoaiKhoan.DIEN).Sum(d => d.ThanhTien);
    public decimal TienNuoc => Dongs.Where(d => d.LoaiKhoan == LoaiKhoan.NUOC).Sum(d => d.ThanhTien);
    public decimal TienDichVu => Dongs.Where(d => d.LoaiKhoan == LoaiKhoan.DICHVU || d.LoaiKhoan == LoaiKhoan.KHAC).Sum(d => d.ThanhTien);
    public decimal TongCong => Dongs.Sum(d => d.ThanhTien);
}

/// <summary>Kết quả tính hóa đơn – có phân loại lỗi để màn hình lập hàng loạt hiển thị đúng nhóm.</summary>
public class KetQuaTinhHoaDon
{
    public const string LoiDaCoHoaDon = "DaCoHoaDon";
    public const string LoiThieuChiSo = "ThieuChiSo";
    public const string LoiKhac = "Khac";

    public bool ThanhCong => DuLieu != null;
    public HoaDonDuKienVM? DuLieu { get; set; }
    public string? Loi { get; set; }
    public string? LoaiLoi { get; set; }
    public HoaDon? HoaDonDaCo { get; set; }
}

public class HoaDonTaoVM
{
    [Required(ErrorMessage = "Vui lòng chọn hợp đồng.")]
    [Display(Name = "Hợp đồng")]
    public int? MaHopDong { get; set; }

    [Range(1, 12, ErrorMessage = "Tháng không hợp lệ.")]
    public int Thang { get; set; }

    [Range(2000, 2100, ErrorMessage = "Năm không hợp lệ.")]
    public int Nam { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Hạn thanh toán")]
    public DateTime? HanThanhToan { get; set; }

    [Range(0, 1_000_000_000, ErrorMessage = "Giảm trừ không hợp lệ.")]
    [Display(Name = "Giảm trừ (₫)")]
    public decimal GiamTru { get; set; }

    [StringLength(500, ErrorMessage = "Ghi chú tối đa 500 ký tự.")]
    [Display(Name = "Ghi chú")]
    public string? GhiChu { get; set; }

    public HoaDonDuKienVM? DuKien { get; set; }
    public string? Loi { get; set; }
    public int? MaHoaDonDaCo { get; set; }
    public List<HopDong> HopDongs { get; set; } = new();
}

public class HoaDonHangLoatVM
{
    public int Thang { get; set; }
    public int Nam { get; set; }
    public DateTime HanThanhToan { get; set; }
    public bool LaTuongLai { get; set; }
    public List<HoaDonDuKienVM> SeLap { get; set; } = new();
    public List<(HopDong HopDong, string Loi)> ThieuChiSo { get; set; } = new();
    public List<(HopDong HopDong, HoaDon HoaDon)> DaCo { get; set; } = new();
    public List<(HopDong HopDong, string Loi)> LoiKhac { get; set; } = new();
}

public class HoaDonLocVM
{
    public int? Thang { get; set; }
    public int? Nam { get; set; }
    public int? MaPhong { get; set; }
    public string? TrangThai { get; set; }
    public int Trang { get; set; } = 1;
}

public class HoaDonIndexVM
{
    public HoaDonLocVM Loc { get; set; } = new();
    public DanhSachTrang<HoaDon> Trang { get; set; } = new();
    public List<Phong> Phongs { get; set; } = new();
    public decimal TongTien { get; set; }
    public decimal TongDaThu { get; set; }
}

public class HoaDonChiTietVM
{
    public HoaDon HoaDon { get; set; } = null!;
    public List<ChiTietHoaDon> Dongs { get; set; } = new();
    public List<ThanhToan> ThanhToans { get; set; } = new();
    public decimal ConNo => HoaDon.TrangThai == TrangThaiHoaDon.DaHuy ? 0 : HoaDon.TongTien - HoaDon.DaThanhToan;
    public bool CoTheSua => HoaDon.TrangThai != TrangThaiHoaDon.DaHuy && HoaDon.DaThanhToan == 0 && ThanhToans.Count == 0;
    public bool CoTheHuy => CoTheSua;
    public bool QuaHan => (HoaDon.TrangThai == TrangThaiHoaDon.ChuaThanhToan || HoaDon.TrangThai == TrangThaiHoaDon.ThanhToanMotPhan)
                          && HoaDon.HanThanhToan < DateTime.Today;
    public ThanhToanFormVM FormThu { get; set; } = new();
}

public class HoaDonSuaVM
{
    public int MaHoaDon { get; set; }
    public string SoHoaDon { get; set; } = "";
    public DateTime NgayLap { get; set; }
    public decimal TongCacKhoan { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập giảm trừ (0 nếu không có).")]
    [Range(0, 1_000_000_000, ErrorMessage = "Giảm trừ không hợp lệ.")]
    [Display(Name = "Giảm trừ (₫)")]
    public decimal? GiamTru { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập hạn thanh toán.")]
    [DataType(DataType.Date)]
    [Display(Name = "Hạn thanh toán")]
    public DateTime? HanThanhToan { get; set; }

    [StringLength(500, ErrorMessage = "Ghi chú tối đa 500 ký tự.")]
    [Display(Name = "Ghi chú")]
    public string? GhiChu { get; set; }
}

// ===================== THANH TOÁN =====================

public class ThanhToanFormVM
{
    public int MaHoaDon { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập số tiền.")]
    [Range(1, 1_000_000_000, ErrorMessage = "Số tiền phải lớn hơn 0.")]
    [Display(Name = "Số tiền (₫)")]
    public decimal? SoTien { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập ngày thanh toán.")]
    [DataType(DataType.Date)]
    [Display(Name = "Ngày thanh toán")]
    public DateTime? NgayThanhToan { get; set; }

    [Required(ErrorMessage = "Vui lòng chọn phương thức.")]
    [Display(Name = "Phương thức")]
    public string PhuongThuc { get; set; } = "TienMat";

    [StringLength(300, ErrorMessage = "Ghi chú tối đa 300 ký tự.")]
    [Display(Name = "Ghi chú")]
    public string? GhiChu { get; set; }

    public string? ReturnUrl { get; set; }
}

public class ThuTienVM
{
    public HoaDon HoaDon { get; set; } = null!;
    public decimal ConNo => HoaDon.TongTien - HoaDon.DaThanhToan;
    public ThanhToanFormVM Form { get; set; } = new();
}

public class ThanhToanLocVM
{
    [DataType(DataType.Date)] public DateTime? TuNgay { get; set; }
    [DataType(DataType.Date)] public DateTime? DenNgay { get; set; }
    public string? PhuongThuc { get; set; }
    public int Trang { get; set; } = 1;
}

public class ThanhToanIndexVM
{
    public ThanhToanLocVM Loc { get; set; } = new();
    public DanhSachTrang<ThanhToan> Trang { get; set; } = new();
    public decimal TongDaThu { get; set; }
    public decimal TongTienMat { get; set; }
    public decimal TongChuyenKhoan { get; set; }
    public int SoPhieu { get; set; }
}

public class CongNoIndexVM
{
    public int? MaPhong { get; set; }
    public bool ChiQuaHan { get; set; }
    public DanhSachTrang<vw_CongNo> Trang { get; set; } = new();
    public List<Phong> Phongs { get; set; } = new();
    public decimal TongNo { get; set; }
    public int SoHoaDon { get; set; }
    public int SoQuaHan { get; set; }
    public decimal TongNoQuaHan { get; set; }
    public List<CongNoGopVM> GopTheoPhong { get; set; } = new();
}

public class CongNoGopVM
{
    public int MaPhong { get; set; }
    public string TenPhong { get; set; } = "";
    public int MaKhachThue { get; set; }
    public string NguoiDaiDien { get; set; } = "";
    public string SoDienThoai { get; set; } = "";
    public int SoHoaDon { get; set; }
    public decimal TongNo { get; set; }
    public int SoNgayQuaHanLonNhat { get; set; }
}
