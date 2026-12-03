# Kiểm thử chấp nhận (mục 7 của đề bài) – chạy khi web đang chạy ở http://localhost:5207
# Cách chạy:  powershell -ExecutionPolicy Bypass -File Tests\KiemThuChapNhan.ps1
# LƯU Ý: script chạy lại Database\QuanLyNhaTro.sql ở đầu và cuối (dữ liệu sẽ trở về dữ liệu mẫu).
param([string]$Base = "http://localhost:5207")
$ErrorActionPreference = "Stop"
$sql = Join-Path $PSScriptRoot "..\Database\QuanLyNhaTro.sql"
$script:dat = 0; $script:truot = 0
function KQ($ten, $ok, $chiTiet = "") { if ($ok) { $script:dat++; Write-Output "  [DAT]   $ten $chiTiet" } else { $script:truot++; Write-Output "  [TRUOT] $ten $chiTiet" } }
function Q($q) { (sqlcmd -S "(localdb)\MSSQLLocalDB" -d QuanLyNhaTro -f 65001 -h -1 -W -Q "SET NOCOUNT ON; $q" | Where-Object { $_ -ne "" }) }
function ResetDb { sqlcmd -S "(localdb)\MSSQLLocalDB" -f 65001 -b -i $sql | Out-Null }
function DangNhap($u, $p) {
    $s = New-Object Microsoft.PowerShell.Commands.WebRequestSession
    $r = Invoke-WebRequest "$Base/TaiKhoan/DangNhap" -WebSession $s -UseBasicParsing
    $tok = [regex]::Match($r.Content, 'name="__RequestVerificationToken" type="hidden" value="([^"]+)"').Groups[1].Value
    $r = Invoke-WebRequest "$Base/TaiKhoan/DangNhap" -Method Post -Body @{ TenDangNhap = $u; MatKhau = $p; __RequestVerificationToken = $tok } -WebSession $s -UseBasicParsing
    $tok = [regex]::Match($r.Content, 'name="__RequestVerificationToken" type="hidden" value="([^"]+)"').Groups[1].Value
    return @{ S = $s; Tok = $tok; Html = $r.Content }
}
function Get($ss, $url) { (Invoke-WebRequest "$Base$url" -WebSession $ss.S -UseBasicParsing).Content }
function Post($ss, $url, $body) {
    $body["__RequestVerificationToken"] = $ss.Tok
    try { $r = Invoke-WebRequest "$Base$url" -Method Post -Body $body -WebSession $ss.S -UseBasicParsing -MaximumRedirection 5; return @{ Code = 200; Html = $r.Content; Url = $r.BaseResponse.ResponseUri.AbsolutePath } }
    catch { return @{ Code = $_.Exception.Response.StatusCode.value__; Html = ""; Url = "" } }
}
function Code($ss, $url) {
    try { $r = Invoke-WebRequest "$Base$url" -WebSession $ss.S -UseBasicParsing; "200|" + $r.BaseResponse.ResponseUri.AbsolutePath }
    catch { "" + $_.Exception.Response.StatusCode.value__ + "|" + $_.Exception.Response.ResponseUri.AbsolutePath }
}

Write-Output "== Reset DB =="; ResetDb
$a = DangNhap "admin" "admin123"
KQ "Đăng nhập admin" ($a.Html -match "Trần Văn Chủ")

Write-Output "== Dashboard / phòng =="
$h = Get $a "/"
KQ "Tỉ lệ lấp đầy 66,7%" ($h -match "66,7%")
KQ "Tổng công nợ 11.388.000 ₫" ($h -match "11\.388\.000 ₫")
KQ "Sắp hết hạn có HDTP-002 & HDTP-006" (($h -match "HDTP-002") -and ($h -match "HDTP-006"))
$tt = Q "SELECT TrangThai + ':' + CAST(COUNT(*) AS VARCHAR) FROM Phong GROUP BY TrangThai ORDER BY TrangThai"
KQ "12 phòng: 8 thuê/3 trống/1 bảo trì" (($tt -join ",") -eq "BaoTri:1,DangThue:8,Trong:3") ($tt -join ",")
$tk = Get $a "/ThongKe"
KQ "Thống kê phòng trống: P104, P204, P303 + 'Chưa từng cho thuê'" (($tk -match ">P104<") -and ($tk -match ">P204<") -and ($tk -match ">P303<") -and ($tk -match "Chưa từng cho thuê"))

Write-Output "== Hóa đơn mẫu =="
$id = Q "SELECT MaHoaDon FROM HoaDon WHERE SoHoaDon='HD202608-P101'"
$h = Get $a "/HoaDon/ChiTiet/$id"
KQ "HD202608-P101 tổng 3.097.500 ₫" ($h -match "3\.097\.500 ₫")
KQ "Đọc số thành chữ" ($h -match "Ba triệu không trăm chín mươi bảy nghìn năm trăm đồng")

Write-Output "== Công nợ =="
$h = Get $a "/CongNo"
foreach ($p in @(@("HD202608-P201","1.132.500"),@("HD202609-P102","2.087.000"),@("HD202609-P201","3.173.500"),@("HD202609-P203","4.995.000"))) {
    KQ "Công nợ $($p[0]) = $($p[1])" ($h -match "$($p[0])</a>[\s\S]*?fw-semibold"">$([regex]::Escape($p[1])) ₫")
}

Write-Output "== Tra cứu =="
$h = Get $a "/TraCuu?tab=khach&tuKhoa=Phan%20V%C4%83n%20Ph%C3%BAc"
KQ "Phúc: P204 đại diện + P301 ở cùng" (($h -match "P204</a></td>[\s\S]*?Đại diện[\s\S]*?31/03/2026") -and ($h -match "P301</a></td>[\s\S]*?Ở cùng[\s\S]*?Đang ở"))
$h = Get $a "/TraCuu?tab=khach&tuKhoa=L%C3%BD%20Th%E1%BB%8B%20Oanh"
KQ "Oanh: đã thuê P104, hiện không thuê" (($h -match "P104") -and ($h -match "Hiện không thuê phòng nào"))

Write-Output "== Lập hóa đơn kỳ 10/2026 =="
$r = Post $a "/HoaDon/Tao" @{ MaHopDong = 1; Thang = 10; Nam = 2026; HanThanhToan = "2026-11-10"; GiamTru = 0 }
$v = Q "SELECT CAST(TongTien AS VARCHAR) FROM HoaDon WHERE SoHoaDon='HD202610-P101'"
KQ "Lập lẻ P101 kỳ 10 = 3.073.000" ($v -eq "3073000") "($v)"
$ct = Q "SELECT LoaiKhoan+'|'+NoiDung+'|'+CAST(SoLuong AS VARCHAR)+'|'+CAST(ThanhTien AS VARCHAR) FROM ChiTietHoaDon c JOIN HoaDon h ON h.MaHoaDon=c.MaHoaDon WHERE h.SoHoaDon='HD202610-P101' ORDER BY MaChiTiet"
Write-Output ("      " + ($ct -join "`n      "))
$r2 = Post $a "/HoaDon/Tao" @{ MaHopDong = 1; Thang = 10; Nam = 2026; GiamTru = 0 }
KQ "Chặn lập trùng P101 kỳ 10" ((Q "SELECT COUNT(*) FROM HoaDon WHERE MaHopDong=1 AND Thang=10 AND Nam=2026") -eq "1")
$xt = Get $a "/HoaDon/HangLoat?thang=10&nam=2026"
KQ "Xem trước hàng loạt: 7 sẽ lập, 1 đã có" (([regex]::Matches($xt, 'name="maHopDongs"').Count -eq 7) -and ($xt -match "HD202610-P101"))
$body = @{ thang = 10; nam = 2026; hanThanhToan = "2026-11-10" }
$ids = [regex]::Matches($xt, 'name="maHopDongs" value="(\d+)"') | ForEach-Object { $_.Groups[1].Value }
$form = "thang=10&nam=2026&hanThanhToan=2026-11-10&__RequestVerificationToken=$([uri]::EscapeDataString($a.Tok))&" + (($ids | ForEach-Object { "maHopDongs=$_" }) -join "&")
Invoke-WebRequest "$Base/HoaDon/HangLoat" -Method Post -Body $form -ContentType "application/x-www-form-urlencoded" -WebSession $a.S -UseBasicParsing | Out-Null
KQ "Kỳ 10/2026 có tổng 8 hóa đơn" ((Q "SELECT COUNT(*) FROM HoaDon WHERE Thang=10 AND Nam=2026 AND TrangThai<>'DaHuy'") -eq "8")
$v = Q "SELECT CAST(TongTien AS VARCHAR) FROM HoaDon WHERE SoHoaDon='HD202610-P203'"
KQ "P203 kỳ 10 = 4.870.000" ($v -eq "4870000") "($v)"
KQ "Chỉ số kỳ 10 bị khóa sau khi lập HĐ" ((Get $a "/ChiSo?thang=10&nam=2026") -match "Đã lập HĐ")

Write-Output "== Thanh toán =="
$idP = Q "SELECT MaHoaDon FROM HoaDon WHERE SoHoaDon='HD202610-P101'"
$r = Post $a "/ThanhToan/ThuTien" @{ MaHoaDon = $idP; SoTien = 5000000; NgayThanhToan = (Get-Date -Format yyyy-MM-dd); PhuongThuc = "TienMat" }
KQ "Chặn thu vượt số nợ" ((Q "SELECT COUNT(*) FROM ThanhToan WHERE MaHoaDon=$idP") -eq "0")
$r = Post $a "/ThanhToan/ThuTien" @{ MaHoaDon = $idP; SoTien = 1000000; NgayThanhToan = (Get-Date).AddDays(1).ToString("yyyy-MM-dd"); PhuongThuc = "TienMat" }
KQ "Chặn ngày thanh toán tương lai" ((Q "SELECT COUNT(*) FROM ThanhToan WHERE MaHoaDon=$idP") -eq "0")
$r = Post $a "/ThanhToan/ThuTien" @{ MaHoaDon = $idP; SoTien = 1000000; NgayThanhToan = (Get-Date -Format yyyy-MM-dd); PhuongThuc = "ChuyenKhoan" }
KQ "Thu 1 phần -> ThanhToanMotPhan" ((Q "SELECT TrangThai+'|'+CAST(DaThanhToan AS VARCHAR) FROM HoaDon WHERE MaHoaDon=$idP") -eq "ThanhToanMotPhan|1000000")
KQ "Người thu = họ tên đăng nhập" ((Q "SELECT NguoiThu FROM ThanhToan WHERE MaHoaDon=$idP") -eq "Trần Văn Chủ")
$r = Post $a "/ThanhToan/ThuTien" @{ MaHoaDon = $idP; SoTien = 2073000; NgayThanhToan = (Get-Date -Format yyyy-MM-dd); PhuongThuc = "TienMat" }
KQ "Thu đủ -> DaThanhToan" ((Q "SELECT TrangThai FROM HoaDon WHERE MaHoaDon=$idP") -eq "DaThanhToan")
$idTT = Q "SELECT TOP 1 MaThanhToan FROM ThanhToan WHERE MaHoaDon=$idP ORDER BY MaThanhToan DESC"
$r = Post $a "/ThanhToan/Xoa/$idTT" @{}
KQ "Xóa phiếu thu -> tính lại ThanhToanMotPhan" ((Q "SELECT TrangThai+'|'+CAST(DaThanhToan AS VARCHAR) FROM HoaDon WHERE MaHoaDon=$idP") -eq "ThanhToanMotPhan|1000000")
$r = Post $a "/HoaDon/Huy/$idP" @{}
KQ "Không hủy được hóa đơn đã thu tiền" ((Q "SELECT TrangThai FROM HoaDon WHERE MaHoaDon=$idP") -ne "DaHuy")

Write-Output "== Chỉ số =="
$r = Post $a "/ChiSo/Luu" @{ Thang = 11; Nam = 2026; "Dongs[0].MaPhong" = 1; "Dongs[0].CsDienMoi" = 1700; "Dongs[0].CsNuocMoi" = 330 }
KQ "Chặn chỉ số mới < cũ (báo lỗi tại dòng)" (($r.Html -match "nhỏ hơn chỉ số cũ") -and ((Q "SELECT COUNT(*) FROM ChiSoDienNuoc WHERE Thang=11") -eq "0"))
$r = Post $a "/ChiSo/Luu" @{ Thang = 11; Nam = 2026; "Dongs[0].MaPhong" = 1; "Dongs[0].CsDienMoi" = 2100; "Dongs[0].CsNuocMoi" = 327 }
KQ "Lưu chỉ số kỳ 11 + cảnh báo tiêu thụ bất thường" (((Q "SELECT CAST(ChiSoDienCu AS VARCHAR)+'-'+CAST(ChiSoDienMoi AS VARCHAR)+'|'+NguoiGhi FROM ChiSoDienNuoc WHERE MaPhong=1 AND Thang=11") -eq "1775-2100|Trần Văn Chủ") -and ($r.Html -match "Tiêu thụ bất thường"))
$r = Post $a "/ChiSo/Luu" @{ Thang = 12; Nam = 2026; "Dongs[0].MaPhong" = 1; "Dongs[0].CsDienMoi" = 2200; "Dongs[0].CsNuocMoi" = 330 }
KQ "Chặn ghi chỉ số kỳ tương lai" ((Q "SELECT COUNT(*) FROM ChiSoDienNuoc WHERE Thang=12 AND Nam=2026") -eq "0")

Write-Output "== Khách thuê & hợp đồng =="
$r = Post $a "/KhachThue/Them" @{ HoTen = "Khách Test"; NgaySinh = "2015-01-01"; CCCD = "123456789012"; SoDienThoai = "0911222333" }
KQ "Chặn khách dưới 16 tuổi" ((Q "SELECT COUNT(*) FROM KhachThue WHERE CCCD='123456789012'") -eq "0")
$r = Post $a "/KhachThue/Them" @{ HoTen = "Khách Test"; NgaySinh = "2000-01-01"; CCCD = "079202001234"; SoDienThoai = "0911222333" }
KQ "Chặn trùng CCCD" ((Q "SELECT COUNT(*) FROM KhachThue WHERE HoTen=N'Khách Test'") -eq "0")
$r = Post $a "/KhachThue/Them" @{ HoTen = "Khách Test"; NgaySinh = "2000-01-01"; CCCD = "12345"; SoDienThoai = "911222333"; Email = "abc" }
KQ "Validation CCCD/SĐT/Email" (($r.Html -match "CCCD phải gồm đúng 12 chữ số") -and ($r.Html -match "bắt đầu bằng 0") -and ($r.Html -match "Email không đúng định dạng"))
$r = Post $a "/KhachThue/ThemNhanh" @{ HoTen = "Khách Test"; NgaySinh = "2000-01-01"; CCCD = "123456789012"; SoDienThoai = "0911222333"; GioiTinh = "Nam" }
$kt = $r.Html | ConvertFrom-Json
KQ "Thêm nhanh khách (AJAX)" ($kt.ok -eq $true)
$r = Post $a "/HopDong/Tao" @{ MaPhong = 4; MaKhachDaiDien = $kt.id; NguoiOCung = 1; NgayLap = (Get-Date -Format yyyy-MM-dd); NgayBatDau = (Get-Date -Format yyyy-MM-dd); NgayKetThuc = (Get-Date).AddYears(1).ToString("yyyy-MM-dd"); GiaThue = 3200000; TienCoc = 3200000; ChiSoDienBanDau = 1902; ChiSoNuocBanDau = 394 }
KQ "Chặn khách đang ở HĐ khác" ($r.Html -match "đang ở trong hợp đồng hiệu lực khác")
$r = Post $a "/HopDong/Tao" @{ MaPhong = 12; MaKhachDaiDien = $kt.id; NgayLap = (Get-Date -Format yyyy-MM-dd); NgayBatDau = (Get-Date -Format yyyy-MM-dd); NgayKetThuc = (Get-Date).AddYears(1).ToString("yyyy-MM-dd"); GiaThue = 3200000; TienCoc = 3200000; ChiSoDienBanDau = 0; ChiSoNuocBanDau = 0 }
KQ "Chặn lập HĐ cho phòng bảo trì" ($r.Html -match "Chỉ được lập hợp đồng cho phòng Trống")
$r = Post $a "/HopDong/Tao" @{ MaPhong = 4; MaKhachDaiDien = $kt.id; NgayLap = (Get-Date -Format yyyy-MM-dd); NgayBatDau = (Get-Date -Format yyyy-MM-dd); NgayKetThuc = (Get-Date).AddDays(-1).ToString("yyyy-MM-dd"); GiaThue = 3200000; TienCoc = 3200000; ChiSoDienBanDau = 1902; ChiSoNuocBanDau = 394 }
KQ "Chặn ngày kết thúc trước ngày bắt đầu" ($r.Html -match "Ngày kết thúc phải sau ngày bắt đầu")
$dvBody = "MaPhong=4&MaKhachDaiDien=$($kt.id)&NgayLap=$(Get-Date -Format yyyy-MM-dd)&NgayBatDau=$(Get-Date -Format yyyy-MM-dd)&NgayKetThuc=$((Get-Date).AddYears(1).ToString('yyyy-MM-dd'))&GiaThue=3200000&TienCoc=3200000&ChiSoDienBanDau=1902&ChiSoNuocBanDau=394" +
          "&DichVus[0].MaDichVu=3&DichVus[0].Chon=true&DichVus[0].SoLuong=1&DichVus[1].MaDichVu=4&DichVus[1].Chon=true&DichVus[1].SoLuong=9&DichVus[2].MaDichVu=5&DichVus[2].Chon=true&DichVus[2].SoLuong=2" +
          "&__RequestVerificationToken=$([uri]::EscapeDataString($a.Tok))"
$r = Invoke-WebRequest "$Base/HopDong/Tao" -Method Post -Body $dvBody -ContentType "application/x-www-form-urlencoded" -WebSession $a.S -UseBasicParsing
$hd = Q "SELECT SoHopDong+'|'+TrangThai+'|'+CAST(SoNguoiO AS VARCHAR) FROM HopDong WHERE MaPhong=4 AND TrangThai='HieuLuc'"
KQ "Tạo HĐ HDTP-011 cho P104" ($hd -eq "HDTP-011|HieuLuc|1") "($hd)"
KQ "Phòng P104 -> DangThue" ((Q "SELECT TrangThai FROM Phong WHERE MaPhong=4") -eq "DangThue")
$dv = Q "SELECT CAST(MaDichVu AS VARCHAR)+':'+CAST(SoLuong AS VARCHAR) FROM HopDong_DichVu d JOIN HopDong h ON h.MaHopDong=d.MaHopDong WHERE h.SoHopDong='HDTP-011' ORDER BY MaDichVu"
KQ "Dịch vụ: TheoPhong=1, TheoNguoi=số người, TheoSoLuong=nhập" (($dv -join ",") -eq "3:1,4:1,5:2") ($dv -join ",")
$maHd = Q "SELECT MaHopDong FROM HopDong WHERE SoHopDong='HDTP-011'"
$k2 = (Post $a "/KhachThue/ThemNhanh" @{ HoTen = "Người Ở Cùng"; NgaySinh = "1999-05-05"; CCCD = "123456789013"; SoDienThoai = "0911222334" }).Html | ConvertFrom-Json
$r = Post $a "/HopDong/ThemNguoi" @{ maHopDong = $maHd; maKhachThue = $k2.id; ngayVao = (Get-Date -Format yyyy-MM-dd) }
KQ "Thêm người ở -> SoNguoiO=2, Rác=2" (((Q "SELECT SoNguoiO FROM HopDong WHERE MaHopDong=$maHd") -eq "2") -and ((Q "SELECT SoLuong FROM HopDong_DichVu WHERE MaHopDong=$maHd AND MaDichVu=4") -eq "2"))
$r = Post $a "/HopDong/GhiNgayRa" @{ maHopDong = $maHd; maKhachThue = $k2.id; ngayRa = (Get-Date -Format yyyy-MM-dd) }
KQ "Ghi ngày ra -> SoNguoiO=1, Rác=1" (((Q "SELECT SoNguoiO FROM HopDong WHERE MaHopDong=$maHd") -eq "1") -and ((Q "SELECT SoLuong FROM HopDong_DichVu WHERE MaHopDong=$maHd AND MaDichVu=4") -eq "1"))
$r = Post $a "/HopDong/GiaHan" @{ MaHopDong = $maHd; NgayKetThucMoi = "2026-01-01"; GiaThueMoi = 3300000 }
KQ "Chặn gia hạn ngày trước ngày cũ" ($r.Html -match "phải sau ngày kết thúc cũ")
$r = Post $a "/HopDong/GiaHan" @{ MaHopDong = $maHd; NgayKetThucMoi = (Get-Date).AddYears(2).ToString("yyyy-MM-dd"); GiaThueMoi = 3300000 }
KQ "Gia hạn + đổi giá" ((Q "SELECT CAST(GiaThue AS VARCHAR) FROM HopDong WHERE MaHopDong=$maHd") -eq "3300000")
$kt2 = Get $a "/HopDong/KetThuc/2"
KQ "Kết thúc HĐ: cảnh báo kỳ cuối + hoàn cọc dự kiến" (($kt2 -match "chưa ghi chỉ số") -and ($kt2 -match "chưa lập hóa đơn") -and ($kt2 -match "5\.577\.000") -and ($kt2 -match "Khách cần trả thêm[\s\S]{0,200}3\.077\.000"))
$r = Post $a "/HopDong/KetThuc" @{ MaHopDong = 2; NgayTraPhong = (Get-Date -Format yyyy-MM-dd) }
KQ "Kết thúc HDTP-002 -> phòng P102 Trống, ghi NgayRa + GhiChu cọc" (((Q "SELECT TrangThai FROM Phong WHERE MaPhong=2") -eq "Trong") -and ((Q "SELECT COUNT(*) FROM HopDong_KhachThue WHERE MaHopDong=2 AND NgayRa IS NULL") -eq "0") -and ((Q "SELECT GhiChu FROM HopDong WHERE MaHopDong=2") -match "khách cần trả thêm 3\.077\.000đ"))
$r = Post $a "/HopDong/Huy/$maHd" @{}
KQ "Hủy HĐ chưa có hóa đơn -> DaHuy, phòng Trống" (((Q "SELECT TrangThai FROM HopDong WHERE MaHopDong=$maHd") -eq "DaHuy") -and ((Q "SELECT TrangThai FROM Phong WHERE MaPhong=4") -eq "Trong"))

Write-Output "== Phòng / dịch vụ =="
$r = Post $a "/Phong/Them" @{ TenPhong = "P101"; MaLoaiPhong = 1; Tang = 1; GiaThue = 2500000; TrangThai = "Trong" }
KQ "Chặn trùng tên phòng" ($r.Html -match "đã tồn tại")
$r = Post $a "/Phong/Sua" @{ MaPhong = 1; TenPhong = "P101"; MaLoaiPhong = 1; Tang = 1; GiaThue = 2600000; TrangThai = "BaoTri" }
KQ "Chặn chuyển tay phòng đang thuê" ((Q "SELECT TrangThai FROM Phong WHERE MaPhong=1") -eq "DangThue")
$r = Post $a "/Phong/Xoa/1" @{}
KQ "Chặn xóa phòng đã có hợp đồng" ((Q "SELECT COUNT(*) FROM Phong WHERE MaPhong=1") -eq "1")
$r = Post $a "/LoaiPhong/Xoa/1" @{}
KQ "Chặn xóa loại phòng đang dùng" ((Q "SELECT COUNT(*) FROM LoaiPhong WHERE MaLoaiPhong=1") -eq "1")
$r = Post $a "/DichVu/Sua" @{ MaDichVu = 1; MaCode = "DIEN"; TenDichVu = "Điện"; DonViTinh = "kWh"; DonGia = 3800; CachTinh = "TheoChiSo"; DangApDung = "true"; GhiChuThayDoiGia = "Test đổi giá" }
KQ "Đổi giá điện -> ghi LichSuGiaDichVu" ((Q "SELECT CAST(GiaCu AS VARCHAR)+'>'+CAST(GiaMoi AS VARCHAR)+'|'+NguoiCapNhat FROM LichSuGiaDichVu WHERE GhiChu=N'Test đổi giá'") -eq "3500>3800|Trần Văn Chủ")
$r = Post $a "/DichVu/Sua" @{ MaDichVu = 1; MaCode = "DIEN"; TenDichVu = "Điện"; DonViTinh = "kWh"; DonGia = 3800; CachTinh = "TheoPhong"; DangApDung = "true" }
KQ "Chặn đổi cách tính của DIEN" ((Q "SELECT CachTinh FROM DichVu WHERE MaDichVu=1") -eq "TheoChiSo")
KQ "Hóa đơn cũ giữ đơn giá 3.500" ((Q "SELECT CAST(DonGia AS VARCHAR) FROM ChiTietHoaDon c JOIN HoaDon h ON h.MaHoaDon=c.MaHoaDon WHERE h.SoHoaDon='HD202610-P101' AND c.LoaiKhoan='DIEN'") -eq "3500")
$r = Post $a "/DichVu/Xoa/3" @{}
KQ "Chặn xóa dịch vụ đã có trong hóa đơn" ((Q "SELECT COUNT(*) FROM DichVu WHERE MaDichVu=3") -eq "1")

Write-Output "== Phân quyền nhân viên =="
$n = DangNhap "nhanvien" "nhanvien123"
KQ "nhanvien đăng nhập" ($n.Html -match "Nguyễn Thị Quản Lý")
KQ "nhanvien: /DichVu/Sua/1 -> 403" ((Code $n "/DichVu/Sua/1") -eq "403|/TaiKhoan/KhongCoQuyen")
KQ "nhanvien: /TaiKhoan -> 403" ((Code $n "/TaiKhoan") -eq "403|/TaiKhoan/KhongCoQuyen")
KQ "nhanvien: trang DichVu không có nút sửa giá" (-not ((Get $n "/DichVu") -match "Sửa giá"))
KQ "nhanvien: menu không có Tài khoản" (-not ((Get $n "/") -match 'asp-controller="TaiKhoan" asp-action="Index"|href="/TaiKhoan"'))
$r = Post $n "/Phong/Xoa/11" @{}
KQ "nhanvien: POST xóa phòng bị chặn" ((Q "SELECT COUNT(*) FROM Phong WHERE MaPhong=11") -eq "1")
$idHuy = Q "SELECT MaHoaDon FROM HoaDon WHERE SoHoaDon='HD202610-P203'"
$r = Post $n "/HoaDon/Huy/$idHuy" @{}
KQ "nhanvien: POST hủy hóa đơn bị chặn" ((Q "SELECT TrangThai FROM HoaDon WHERE MaHoaDon=$idHuy") -ne "DaHuy")
$r = Post $n "/ThanhToan/ThuTien" @{ MaHoaDon = $idHuy; SoTien = 100000; NgayThanhToan = (Get-Date -Format yyyy-MM-dd); PhuongThuc = "TienMat" }
KQ "nhanvien: thu tiền được, NguoiThu = Nguyễn Thị Quản Lý" ((Q "SELECT NguoiThu FROM ThanhToan WHERE MaHoaDon=$idHuy") -eq "Nguyễn Thị Quản Lý")

Write-Output "== Tài khoản =="
$r = Post $a "/TaiKhoan/KhoaMo/2" @{}
$x = DangNhap "nhanvien" "nhanvien123"
KQ "Tài khoản bị khóa không đăng nhập được" ($x.Html -match "Tài khoản đã bị khóa")
KQ "Phiên của nhân viên bị khóa bị đăng xuất" ((Code $n "/Phong") -like "200|/TaiKhoan/DangNhap")

Write-Output "== Reset DB về dữ liệu mẫu =="; ResetDb
Write-Output ""; Write-Output "KET QUA: $script:dat dat, $script:truot truot"
