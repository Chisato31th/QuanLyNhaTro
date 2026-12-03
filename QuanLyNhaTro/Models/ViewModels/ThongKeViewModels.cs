using QuanLyNhaTro.Models.Entities;

namespace QuanLyNhaTro.Models.ViewModels;

// ===================== DASHBOARD =====================

public class DashboardVM
{
    public int TongPhong { get; set; }
    public int DangThue { get; set; }
    public int Trong { get; set; }
    public int BaoTri { get; set; }
    public double TiLeLapDay => TongPhong == 0 ? 0 : (double)DangThue / TongPhong;
    public decimal ThucThuThangNay { get; set; }
    public decimal TongCongNo { get; set; }
    public int SoHoaDonNo { get; set; }
    public int SoHoaDonQuaHan { get; set; }
    public List<HopDong> HopDongSapHetHan { get; set; } = new();
    public int ThangKyTruoc { get; set; }
    public int NamKyTruoc { get; set; }
    public List<HopDong> PhongChuaGhiChiSo { get; set; } = new();
    public List<CongNoGopVM> Top5No { get; set; } = new();
    public List<string> NhanThucThu6Thang { get; set; } = new();
    public List<decimal> ThucThu6Thang { get; set; } = new();
}

// ===================== THỐNG KÊ PHÒNG =====================

public class PhongTrongDongVM
{
    public Phong Phong { get; set; } = null!;
    public DateTime? NgayTraPhongGanNhat { get; set; }
    public int? SoNgayTrong { get; set; }
}

public class LapDayTangVM
{
    public int Tang { get; set; }
    public int TongPhong { get; set; }
    public int DangThue { get; set; }
    public int Trong { get; set; }
    public int BaoTri { get; set; }
    public double TiLe => TongPhong == 0 ? 0 : (double)DangThue / TongPhong;
}

public class ThongKePhongVM
{
    public List<PhongTrongDongVM> PhongTrongs { get; set; } = new();
    public int TongPhong { get; set; }
    public int DangThue { get; set; }
    public int Trong { get; set; }
    public int BaoTri { get; set; }
    public double TiLeLapDay => TongPhong == 0 ? 0 : (double)DangThue / TongPhong;
    public List<LapDayTangVM> TheoTang { get; set; } = new();
}

// ===================== THỐNG KÊ DOANH THU =====================

public class DoanhThuThangVM
{
    public int Thang { get; set; }
    public int SoHoaDon { get; set; }
    public decimal TienPhong { get; set; }
    public decimal TienDien { get; set; }
    public decimal TienNuoc { get; set; }
    public decimal TienDichVu { get; set; }
    public decimal GiamTru { get; set; }
    public decimal PhaiThu { get; set; }
    public decimal DaThu { get; set; }
    public decimal ConNo { get; set; }
    /// <summary>Thực thu theo ngày thanh toán (từ bảng ThanhToan).</summary>
    public decimal ThucThu { get; set; }
}

public class DoanhThuPhongVM
{
    public int MaPhong { get; set; }
    public string TenPhong { get; set; } = "";
    public int SoHoaDon { get; set; }
    public decimal TienPhong { get; set; }
    public decimal DienNuoc { get; set; }
    public decimal TienDichVu { get; set; }
    public decimal PhaiThu { get; set; }
    public decimal DaThu { get; set; }
    public decimal ConNo => PhaiThu - DaThu;
}

public class ThongKeDoanhThuVM
{
    public int Nam { get; set; }
    public List<int> CacNam { get; set; } = new();
    public List<DoanhThuThangVM> Thangs { get; set; } = new();
    public List<DoanhThuPhongVM> TheoPhong { get; set; } = new();
    public DoanhThuThangVM Tong => new()
    {
        SoHoaDon = Thangs.Sum(x => x.SoHoaDon), TienPhong = Thangs.Sum(x => x.TienPhong), TienDien = Thangs.Sum(x => x.TienDien),
        TienNuoc = Thangs.Sum(x => x.TienNuoc), TienDichVu = Thangs.Sum(x => x.TienDichVu), GiamTru = Thangs.Sum(x => x.GiamTru),
        PhaiThu = Thangs.Sum(x => x.PhaiThu), DaThu = Thangs.Sum(x => x.DaThu), ConNo = Thangs.Sum(x => x.ConNo), ThucThu = Thangs.Sum(x => x.ThucThu)
    };
}

// ===================== TRA CỨU LỊCH SỬ THUÊ =====================

public class TraCuuVM
{
    /// <summary>"khach" | "phong"</summary>
    public string Tab { get; set; } = "khach";
    public string? TuKhoa { get; set; }
    public int? MaPhong { get; set; }
    public DateTime? TuNgay { get; set; }
    public DateTime? DenNgay { get; set; }
    public List<Phong> Phongs { get; set; } = new();
    public List<TraCuuKhachVM> KetQuaKhach { get; set; } = new();
    public TraCuuPhongVM? KetQuaPhong { get; set; }
    public bool DaTim { get; set; }
}

public class TraCuuKhachVM
{
    public KhachThue Khach { get; set; } = null!;
    public List<HopDong_KhachThue> LanThue { get; set; } = new();
    public decimal TongDaTra { get; set; }
    public decimal ConNo { get; set; }
    public string? DangThuePhong { get; set; }
}

public class TraCuuPhongVM
{
    public Phong Phong { get; set; } = null!;
    public List<HopDong> HopDongs { get; set; } = new();
    public Dictionary<int, decimal> DoanhThuTheoHopDong { get; set; } = new();
    public decimal TongDoanhThu => DoanhThuTheoHopDong.Values.Sum();
}
