namespace QuanLyNhaTro.Models;

public class ErrorViewModel
{
    public string? RequestId { get; set; }
    public bool ShowRequestId => !string.IsNullOrEmpty(RequestId);
    /// <summary>Chi tiết lỗi (chỉ hiển thị khi chạy môi trường Development).</summary>
    public string? ChiTiet { get; set; }
    /// <summary>Lỗi do không kết nối được cơ sở dữ liệu.</summary>
    public bool LoiKetNoiCsdl { get; set; }
}
