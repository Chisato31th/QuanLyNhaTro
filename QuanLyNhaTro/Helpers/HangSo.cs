namespace QuanLyNhaTro.Helpers;

// Các hằng số trạng thái lưu dạng chuỗi trong DB (khớp CHECK constraint trong script SQL),
// kèm hàm trả về nhãn tiếng Việt có dấu và màu badge Bootstrap.

public static class TrangThaiPhong
{
    public const string Trong = "Trong";
    public const string DangThue = "DangThue";
    public const string BaoTri = "BaoTri";
    public static readonly string[] TatCa = { Trong, DangThue, BaoTri };

    public static string Nhan(string? v) => v switch
    {
        Trong => "Trống",
        DangThue => "Đang thuê",
        BaoTri => "Bảo trì",
        _ => v ?? ""
    };

    public static string Mau(string? v) => v switch
    {
        Trong => "success",
        DangThue => "primary",
        BaoTri => "warning",
        _ => "secondary"
    };
}

public static class TrangThaiHopDong
{
    public const string HieuLuc = "HieuLuc";
    public const string DaKetThuc = "DaKetThuc";
    public const string DaHuy = "DaHuy";
    public static readonly string[] TatCa = { HieuLuc, DaKetThuc, DaHuy };

    public static string Nhan(string? v) => v switch
    {
        HieuLuc => "Hiệu lực",
        DaKetThuc => "Đã kết thúc",
        DaHuy => "Đã hủy",
        _ => v ?? ""
    };

    public static string Mau(string? v) => v switch
    {
        HieuLuc => "success",
        DaKetThuc => "secondary",
        DaHuy => "danger",
        _ => "secondary"
    };
}

public static class TrangThaiHoaDon
{
    public const string ChuaThanhToan = "ChuaThanhToan";
    public const string ThanhToanMotPhan = "ThanhToanMotPhan";
    public const string DaThanhToan = "DaThanhToan";
    public const string DaHuy = "DaHuy";
    public static readonly string[] TatCa = { ChuaThanhToan, ThanhToanMotPhan, DaThanhToan, DaHuy };

    public static string Nhan(string? v) => v switch
    {
        ChuaThanhToan => "Chưa thanh toán",
        ThanhToanMotPhan => "Thanh toán một phần",
        DaThanhToan => "Đã thanh toán",
        DaHuy => "Đã hủy",
        _ => v ?? ""
    };

    public static string Mau(string? v) => v switch
    {
        ChuaThanhToan => "danger",
        ThanhToanMotPhan => "warning",
        DaThanhToan => "success",
        DaHuy => "secondary",
        _ => "secondary"
    };

    /// <summary>Tính trạng thái từ tổng tiền và số đã thu.</summary>
    public static string TinhTrangThai(decimal tongTien, decimal daThu)
        => daThu <= 0 ? ChuaThanhToan : daThu >= tongTien ? DaThanhToan : ThanhToanMotPhan;
}

public static class CachTinhDichVu
{
    public const string TheoChiSo = "TheoChiSo";
    public const string TheoPhong = "TheoPhong";
    public const string TheoNguoi = "TheoNguoi";
    public const string TheoSoLuong = "TheoSoLuong";
    public static readonly string[] TatCa = { TheoChiSo, TheoPhong, TheoNguoi, TheoSoLuong };

    public static string Nhan(string? v) => v switch
    {
        TheoChiSo => "Theo chỉ số",
        TheoPhong => "Theo phòng",
        TheoNguoi => "Theo người",
        TheoSoLuong => "Theo số lượng",
        _ => v ?? ""
    };

    public static string Mau(string? v) => v switch
    {
        TheoChiSo => "danger",
        TheoPhong => "primary",
        TheoNguoi => "info",
        TheoSoLuong => "secondary",
        _ => "secondary"
    };
}

public static class LoaiKhoan
{
    public const string PHONG = "PHONG";
    public const string DIEN = "DIEN";
    public const string NUOC = "NUOC";
    public const string DICHVU = "DICHVU";
    public const string KHAC = "KHAC";

    public static string Nhan(string? v) => v switch
    {
        PHONG => "Tiền phòng",
        DIEN => "Điện",
        NUOC => "Nước",
        DICHVU => "Dịch vụ",
        KHAC => "Khác",
        _ => v ?? ""
    };

    public static string Mau(string? v) => v switch
    {
        PHONG => "primary",
        DIEN => "warning",
        NUOC => "info",
        DICHVU => "success",
        _ => "secondary"
    };
}

public static class PhuongThucThanhToan
{
    public const string TienMat = "TienMat";
    public const string ChuyenKhoan = "ChuyenKhoan";
    public static readonly string[] TatCa = { TienMat, ChuyenKhoan };

    public static string Nhan(string? v) => v switch
    {
        TienMat => "Tiền mặt",
        ChuyenKhoan => "Chuyển khoản",
        _ => v ?? ""
    };

    public static string Mau(string? v) => v switch
    {
        TienMat => "success",
        ChuyenKhoan => "primary",
        _ => "secondary"
    };
}

public static class VaiTro
{
    public const string Admin = "Admin";
    public const string NhanVien = "NhanVien";
    public static readonly string[] TatCa = { Admin, NhanVien };

    public static string Nhan(string? v) => v switch
    {
        Admin => "Chủ nhà (Admin)",
        NhanVien => "Nhân viên",
        _ => v ?? ""
    };

    public static string Mau(string? v) => v switch
    {
        Admin => "danger",
        NhanVien => "info",
        _ => "secondary"
    };
}

/// <summary>Mã code của 2 dịch vụ bắt buộc.</summary>
public static class DichVuBatBuoc
{
    public const string DIEN = "DIEN";
    public const string NUOC = "NUOC";
    public static bool LaBatBuoc(string? maCode) => maCode == DIEN || maCode == NUOC;
}

public static class DanhMucGioiTinh
{
    public static readonly string[] TatCa = { "Nam", "Nữ", "Khác" };
}
