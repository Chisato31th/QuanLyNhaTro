# =====================================================================
#  TẠO CƠ SỞ DỮ LIỆU QuanLyNhaTro TRÊN SQL Server LocalDB
#  Không cần sqlcmd hay SSMS: script tự tách file .sql theo dòng "GO"
#  và chạy từng khối bằng thư viện System.Data.SqlClient có sẵn trong Windows.
#  CẢNH BÁO: script XÓA database QuanLyNhaTro cũ (nếu có) rồi tạo lại kèm dữ liệu mẫu.
# =====================================================================
param(
    [string]$Server = "(localdb)\MSSQLLocalDB",
    [string]$FileSql = (Join-Path $PSScriptRoot "QuanLyNhaTro.sql")
)
$ErrorActionPreference = "Stop"
[Console]::OutputEncoding = [Text.Encoding]::UTF8

Write-Host "== Tạo database QuanLyNhaTro ==" -ForegroundColor Cyan

# 1. Khởi động LocalDB (nếu có lệnh sqllocaldb)
if (Get-Command sqllocaldb -ErrorAction SilentlyContinue) {
    sqllocaldb start MSSQLLocalDB | Out-Null
    Write-Host "LocalDB MSSQLLocalDB: đang chạy."
} else {
    Write-Host "Không thấy lệnh 'sqllocaldb'. Hãy cài 'SQL Server Express LocalDB' trong Visual Studio Installer." -ForegroundColor Yellow
}

# 2. Đọc script (UTF-8) và tách theo dòng GO
if (-not (Test-Path $FileSql)) { throw "Không tìm thấy file script: $FileSql" }
$noiDung = [IO.File]::ReadAllText($FileSql, [Text.Encoding]::UTF8)
$cacKhoi = [regex]::Split($noiDung, '^\s*GO\s*;?\s*$', [Text.RegularExpressions.RegexOptions]::Multiline) |
           Where-Object { $_.Trim() -ne "" }
Write-Host "Đã đọc script: $($cacKhoi.Count) khối lệnh."

# 3. Chạy từng khối
$conn = New-Object System.Data.SqlClient.SqlConnection("Server=$Server;Database=master;Integrated Security=True;Connect Timeout=60")
$conn.Open()
$i = 0
foreach ($khoi in $cacKhoi) {
    $i++
    $cmd = $conn.CreateCommand()
    $cmd.CommandText = $khoi
    $cmd.CommandTimeout = 300
    try { [void]$cmd.ExecuteNonQuery() }
    catch {
        $loi = $_.Exception
        if ($loi.InnerException) { $loi = $loi.InnerException }
        $conn.Close()
        throw "Lỗi ở khối lệnh thứ ${i}: $($loi.Message)"
    }
}
$conn.Close()

# 4. Kiểm tra nhanh
$conn = New-Object System.Data.SqlClient.SqlConnection("Server=$Server;Database=QuanLyNhaTro;Integrated Security=True")
$conn.Open()
$cmd = $conn.CreateCommand(); $cmd.CommandText = "SELECT COUNT(*) FROM Phong"; $soPhong = $cmd.ExecuteScalar()
$cmd.CommandText = "SELECT COUNT(*) FROM HoaDon"; $soHd = $cmd.ExecuteScalar()
$conn.Close()
Write-Host "XONG! Database QuanLyNhaTro đã sẵn sàng: $soPhong phòng, $soHd hóa đơn mẫu." -ForegroundColor Green
Write-Host "Bây giờ mở QuanLyNhaTro.sln bằng Visual Studio và bấm F5. Đăng nhập: admin / admin123"
