using Microsoft.Data.SqlClient;

namespace QuanLyNhaTro.Helpers;

/// <summary>Nhận diện lỗi không kết nối được tới SQL Server / LocalDB để hiện thông báo dễ hiểu.</summary>
public static class LoiCsdl
{
    public const string ThongBao =
        "Không kết nối được tới cơ sở dữ liệu QuanLyNhaTro trên (localdb)\\MSSQLLocalDB. " +
        "Hãy kiểm tra: (1) LocalDB đang chạy – lệnh: sqllocaldb start MSSQLLocalDB; " +
        "(2) database đã được tạo – chạy script Database\\QuanLyNhaTro.sql. Xem mục \"Xử lý sự cố\" trong README.";

    // 2, 53: không tìm thấy server; -2: timeout; 50/-1: lỗi LocalDB runtime; 4060: không mở được database; 233/10054: mất kết nối
    private static readonly HashSet<int> MaLoiKetNoi = new() { -2, -1, 2, 50, 53, 233, 4060, 10054, 10060, 26, 40 };

    public static bool LaLoiKetNoi(Exception? ex)
    {
        for (var e = ex; e != null; e = e.InnerException)
        {
            if (e is SqlException sql && sql.Errors.Cast<SqlError>().Any(x => MaLoiKetNoi.Contains(x.Number))) return true;
            if (e is InvalidOperationException && e.Message.Contains("transient failure", StringComparison.OrdinalIgnoreCase)
                && e.InnerException is SqlException) return true;
        }
        return false;
    }
}
