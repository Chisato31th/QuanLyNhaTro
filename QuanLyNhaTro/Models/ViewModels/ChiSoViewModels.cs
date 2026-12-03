using QuanLyNhaTro.Models.Entities;

namespace QuanLyNhaTro.Models.ViewModels;

/// <summary>Bảng ghi chỉ số của một kỳ.</summary>
public class ChiSoKyVM
{
    public int Thang { get; set; }
    public int Nam { get; set; }
    public bool LaTuongLai { get; set; }
    public List<ChiSoDongVM> Dongs { get; set; } = new();
    public int SoDaGhi => Dongs.Count(d => d.MaChiSo.HasValue);
}

public class ChiSoDongVM
{
    public int MaPhong { get; set; }
    public string TenPhong { get; set; } = "";
    public int MaHopDong { get; set; }
    public string SoHopDong { get; set; } = "";
    public string NguoiDaiDien { get; set; } = "";
    public int? MaChiSo { get; set; }
    public int CsDienCu { get; set; }
    public int? CsDienMoi { get; set; }
    public int CsNuocCu { get; set; }
    public int? CsNuocMoi { get; set; }
    public string? GhiChu { get; set; }
    public bool DaLapHoaDon { get; set; }
    /// <summary>Trung bình tiêu thụ 3 kỳ trước (null nếu chưa có).</summary>
    public double? TbDien { get; set; }
    public double? TbNuoc { get; set; }
    /// <summary>Lỗi tại dòng (sau khi lưu thất bại).</summary>
    public string? Loi { get; set; }
}

/// <summary>Dữ liệu một dòng gửi lên khi bấm "Lưu tất cả".</summary>
public class ChiSoNhapVM
{
    public int MaPhong { get; set; }
    public int? CsDienMoi { get; set; }
    public int? CsNuocMoi { get; set; }
    public string? GhiChu { get; set; }
}

public class ChiSoLuuVM
{
    public int Thang { get; set; }
    public int Nam { get; set; }
    public List<ChiSoNhapVM> Dongs { get; set; } = new();
}

public class ChiSoLichSuVM
{
    public int? MaPhong { get; set; }
    public Phong? Phong { get; set; }
    public List<Phong> Phongs { get; set; } = new();
    public List<ChiSoDienNuoc> ChiSos { get; set; } = new();
    public HashSet<(int Nam, int Thang)> KyDaLapHoaDon { get; set; } = new();
}
