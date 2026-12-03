# Hệ thống quản lý nhà trọ (Đề tài 5)

Web app hỗ trợ chủ nhà quản lý phòng, người thuê, hợp đồng, chỉ số điện nước, hóa đơn, thanh toán – công nợ và thống kê.
Công nghệ: **ASP.NET Core MVC (.NET 10)**, **Entity Framework Core 10** (Database-First), **SQL Server LocalDB**, Cookie Authentication, Bootstrap 5 + Bootstrap Icons, Chart.js, ClosedXML (xuất Excel).

---

## Báo cáo đồ án

Thư mục [`BaoCao/`](BaoCao):

| Tệp | Nội dung |
|---|---|
| `BaoCao_QuanLyNhaTro.docx` | Báo cáo Word (23 trang, không chứa mã nguồn): tổng quan, công nghệ, phân tích – thiết kế (ERD, kiến trúc, quy trình), kết quả kèm ảnh màn hình, kiểm thử, kết luận, hướng dẫn cài đặt |
| `BaoCao_QuanLyNhaTro.pdf` | Bản PDF của báo cáo |
| `SlideThuyetTrinh_QuanLyNhaTro.pptx` | Slide thuyết trình (17 slide) |
| `HinhAnh/` | Ảnh chụp màn hình và sơ đồ dùng trong báo cáo, slide |

Trường Đại học Mở TP.HCM – học phần Lập trình cơ sở dữ liệu – GVHD: Huỳnh Hữu Nghĩa – lớp SE2401C.
Nhóm thực hiện: Nguyễn Công Trường (2451012124), Lê Hà Tấn Phong (2451012074).

---

## 1. Yêu cầu môi trường

| Thành phần | Ghi chú |
|---|---|
| Windows + **Visual Studio 2026** | Workload *ASP.NET and web development*. Dự án nhắm .NET 10 nên cần VS 2026 (VS 2022 không hỗ trợ chính thức .NET 10) |
| **.NET SDK 10** | Kiểm tra: `dotnet --list-sdks` |
| **SQL Server Express LocalDB** | Cài kèm Visual Studio. Kiểm tra: `sqllocaldb info` → phải có `MSSQLLocalDB` |
| `sqlcmd` (tùy chọn) | Có sẵn khi cài LocalDB/SQL Server. Không có thì chạy script bằng SSMS hoặc Visual Studio |
| Internet | Chỉ cần lần đầu để restore NuGet. Bootstrap, Bootstrap Icons, Chart.js đã có sẵn trong `wwwroot/lib`, chạy không cần mạng |

## 2. Cài đặt và chạy

1. **Tạo cơ sở dữ liệu** – cách nhanh nhất: **nhấp đúp `TaoDatabase.bat`** ở thư mục gốc (không cần sqlcmd/SSMS; chạy `Database/CaiDatDatabase.ps1`). Hoặc chạy script thủ công (script tự xóa DB cũ nếu có rồi tạo lại kèm dữ liệu mẫu):
   ```bash
   sqllocaldb start MSSQLLocalDB
   ```
   ```bash
   sqlcmd -S "(localdb)\MSSQLLocalDB" -f 65001 -i Database/QuanLyNhaTro.sql
   ```
   Không có `sqlcmd`: mở `Database/QuanLyNhaTro.sql` bằng SSMS (hoặc *SQL Server Object Explorer* trong Visual Studio), kết nối `(localdb)\MSSQLLocalDB` rồi bấm **Execute**.
2. Mở **`QuanLyNhaTro.sln`** bằng Visual Studio.
3. Bấm **F5** (profile `https` hoặc `http`). Trang đăng nhập mở tại `https://localhost:7198` / `http://localhost:5207`.

Hoặc chạy bằng dòng lệnh: `dotnet run --project QuanLyNhaTro`.

Chuỗi kết nối nằm trong `QuanLyNhaTro/appsettings.json`:
```
Server=(localdb)\MSSQLLocalDB;Database=QuanLyNhaTro;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true
```
Thông tin nhà trọ và số tài khoản nhận tiền (in trên hóa đơn/hợp đồng) cấu hình ở mục `"NhaTro"` cùng file.

### Xử lý sự cố: lỗi "An exception has been raised that is likely due to a transient failure"

Lỗi này nghĩa là ứng dụng **không kết nối được tới LocalDB** (không phải lỗi code). Kiểm tra:
```bash
sqllocaldb info MSSQLLocalDB
```
- `State: Stopped` → chạy `sqllocaldb start MSSQLLocalDB`.
- Nếu start báo *"SQL Server process failed to start"*: thường do một tiến trình `sqlservr.exe` cũ bị treo vẫn giữ file. Mở **Task Manager → Details**, kết thúc `sqlservr.exe`, rồi start lại (hoặc `sqllocaldb stop MSSQLLocalDB -k` rồi start).
- Nếu báo *Cannot open database "QuanLyNhaTro"*: chạy lại script ở bước 1 để tạo lại database.

### Tài khoản mẫu

| Tên đăng nhập | Mật khẩu | Vai trò |
|---|---|---|
| `admin` | `admin123` | Chủ nhà (Admin) – toàn quyền |
| `nhanvien` | `nhanvien123` | Nhân viên quản lý |

Mật khẩu lưu dạng SHA-256 HEX in hoa của chuỗi UTF-8, khớp `HASHBYTES('SHA2_256', ...)` trong script.

### Kiểm thử chấp nhận tự động

Khi web đang chạy ở `http://localhost:5207`, chạy:
```bash
powershell -ExecutionPolicy Bypass -File Tests\KiemThuChapNhan.ps1
```
Script kiểm 65 điểm (số liệu mục 7 của đề, các quy tắc nghiệp vụ, phân quyền) bằng cách gọi HTTP thật rồi đối chiếu DB. **Script chạy lại `QuanLyNhaTro.sql` ở đầu và cuối**, nên dữ liệu sẽ trở về dữ liệu mẫu.

---

## 3. Chức năng – đối chiếu 8 yêu cầu của đề bài

| # | Yêu cầu | Màn hình / chức năng |
|---|---|---|
| 1 | Quản lý phòng và tình trạng sử dụng | **Phòng**: dạng thẻ nhóm theo tầng (xanh lá = Trống, xanh dương = Đang thuê, vàng = Bảo trì; thẻ đang thuê có người đại diện và số người) và dạng bảng; lọc tầng/loại/trạng thái/khoảng giá, tìm tên; thêm/sửa (giá mặc định theo loại phòng); chi tiết phòng (HĐ hiện tại, người đang ở, lịch sử HĐ, chỉ số, hóa đơn gần đây). **Loại phòng**: thêm/sửa/xóa |
| 2 | Quản lý người thuê và hợp đồng | **Khách thuê**: thêm/sửa/xóa, tìm theo tên/CCCD/SĐT, lọc đang thuê/đã trả phòng, chi tiết kèm lịch sử thuê. **Hợp đồng**: danh sách (badge *Sắp hết hạn*/*Quá hạn*), lập HĐ (thêm khách mới bằng modal, người ở cùng, dịch vụ), chi tiết, thêm người/ghi ngày ra, sửa dịch vụ, gia hạn, kết thúc/trả phòng, hủy (Admin), in hợp đồng |
| 3 | Ghi chỉ số điện, nước | **Chỉ số điện nước**: bảng ghi theo kỳ, tự điền CS cũ, tính tiêu thụ bằng JS, báo lỗi tại dòng, cảnh báo tiêu thụ bất thường, nút *Lưu tất cả*; **Lịch sử chỉ số** theo phòng kèm biểu đồ |
| 4 | Cấu hình đơn giá và phí dịch vụ | **Dịch vụ & Đơn giá** (Admin sửa): thêm/sửa/bật-tắt/xóa, ghi lịch sử đổi giá, trang *Lịch sử thay đổi giá*, khu vực xem nhanh giá thuê theo loại phòng/phòng |
| 5 | Lập hóa đơn tiền phòng | **Hóa đơn**: lập lẻ (tính thử trước), lập hàng loạt có trang xem trước, danh sách (tô đỏ quá hạn), chi tiết, in A5, sửa giảm trừ/hạn/ghi chú, hủy (Admin) |
| 6 | Ghi nhận thanh toán và công nợ | **Công nợ & Thanh toán**: thu tiền (từ chi tiết hóa đơn hoặc trang Công nợ), xóa phiếu thu nhầm (Admin), trang Công nợ (từ `vw_CongNo`, lọc phòng, chỉ quá hạn, gộp theo phòng/khách), lịch sử thanh toán (lọc ngày, phương thức, tổng đã thu), xuất Excel |
| 7 | Tra cứu lịch sử thuê | **Tra cứu lịch sử thuê**: tab *Theo khách* và *Theo phòng*, lọc khoảng thời gian |
| 8 | Thống kê phòng trống và doanh thu | **Tổng quan** (Dashboard), **Thống kê** → *Phòng trống & lấp đầy* (số ngày đã trống, biểu đồ tròn, lấp đầy theo tầng) và *Doanh thu* (12 tháng, biểu đồ cột + tròn, theo phòng, xuất Excel) |

### Phân quyền

- Mọi trang đều cần đăng nhập (`AuthorizeFilter` toàn cục). Tài khoản bị khóa không đăng nhập được; nếu bị khóa khi đang đăng nhập thì bị đăng xuất ở request kế tiếp.
- **Admin**: toàn quyền, quản lý tài khoản (thêm, khóa/mở, đặt lại mật khẩu).
- **Nhân viên**: xem mọi dữ liệu; quản lý khách, lập hợp đồng, ghi chỉ số, lập hóa đơn, thu tiền. **Không** được sửa đơn giá/dịch vụ, xóa phòng/loại phòng/khách, hủy hợp đồng/hóa đơn, xóa phiếu thu, quản lý tài khoản – nút bị ẩn và action bị chặn bằng `[Authorize(Roles = "Admin")]` (trả trang 403 *Không có quyền truy cập*). Trang danh sách *Dịch vụ & Đơn giá* nhân viên chỉ xem được ở chế độ chỉ đọc; trang sửa giá trả 403.
- Mọi người dùng đều đổi được mật khẩu của chính mình. Họ tên người đăng nhập được ghi tự động vào `NguoiGhi`, `NguoiThu`, `NguoiCapNhat`.

---

## 4. Công thức tính hóa đơn

Viết trong `Services/HoaDonService.cs` → `TinhAsync()`, dùng chung cho lập lẻ và lập hàng loạt:

| Khoản (`LoaiKhoan`) | Công thức |
|---|---|
| `PHONG` | 1 × `HopDong.GiaThue` |
| `DIEN` | (CS mới − CS cũ) × `DonGia` hiện tại của dịch vụ `DIEN`; `NoiDung` ghi CS cũ, CS mới |
| `NUOC` | (CS mới − CS cũ) × `DonGia` hiện tại của dịch vụ `NUOC` |
| `DICHVU` | mỗi `HopDong_DichVu` có `DichVu.DangApDung = 1` và `CachTinh <> 'TheoChiSo'`: `SoLuong × DonGia` |

- `TienPhong`, `TienDien`, `TienNuoc`, `TienDichVu` = tổng theo từng loại khoản; `TongTien` = tổng các khoản − `GiamTru`.
- `SoHoaDon` = `"HD" + yyyyMM + "-" + TenPhong` (vd `HD202610-P101`). Nếu số này đã bị dùng bởi một hóa đơn **đã hủy** của cùng kỳ (cột `SoHoaDon` là UNIQUE) thì thêm hậu tố `-2`, `-3`…
- `NgayLap` = hôm nay; `HanThanhToan` mặc định ngày 10 của tháng sau kỳ (cho sửa).
- Đơn giá được lưu vào `ChiTietHoaDon`; hóa đơn cũ luôn hiển thị theo đơn giá đã lưu.

Ví dụ kiểm chứng (dữ liệu mẫu): P101 kỳ 10/2026 = 2.500.000 + 78 kWh × 3.500 + 4 m³ × 20.000 + 100.000 + 20.000 + 100.000 = **3.073.000 ₫**; P203 kỳ 10/2026 = **4.870.000 ₫**; lập hàng loạt kỳ 10/2026 tạo **8** hóa đơn.

## 5. Giả định nghiệp vụ

1. **Tháng đầu và tháng cuối hợp đồng vẫn tính đủ 1 tháng tiền phòng** (không chia theo ngày).
2. **Hợp đồng "hiệu lực trong kỳ"** (dùng cho ghi chỉ số và lập hàng loạt): không bị hủy, `NgayBatDau` ≤ cuối tháng của kỳ và (`NgayTraPhong` rỗng hoặc ≥ đầu tháng của kỳ) – giống cách script mẫu lập hóa đơn kỳ 8, 9.
3. **Kỳ chỉ số** là tháng sử dụng; chỉ số được chốt đầu tháng sau. Màn hình ghi chỉ số mặc định mở kỳ của tháng trước. Không ghi cho kỳ ở tương lai (kỳ hiện tại thì được, để chốt khi khách trả phòng giữa tháng).
4. **CS cũ** = CS mới của kỳ gần nhất trước đó của phòng *thuộc hợp đồng hiện tại*; nếu chưa có thì lấy `ChiSoDienBanDau`/`ChiSoNuocBanDau` của hợp đồng. Khi sửa chỉ số một kỳ mà kỳ sau đã có bản ghi (chưa lập hóa đơn), CS cũ của kỳ sau được cập nhật theo.
5. **Cảnh báo tiêu thụ** khi lượng dùng > 2 × trung bình 3 kỳ trước (chỉ cảnh báo, không chặn).
6. **Hạn thanh toán** mặc định ngày 10 tháng sau kỳ, kể cả khi lập muộn (lúc đó hóa đơn quá hạn ngay; giao diện có cảnh báo và cho sửa hạn). Hạn không được trước đầu kỳ.
7. **Chỉ số ban đầu** khi lập hợp đồng mặc định = chỉ số mới nhất đã ghi của phòng (nếu có), cho sửa.
8. **Số lượng dịch vụ**: Theo phòng = 1; Theo người = số người đang ở (tự cập nhật khi thêm người/ghi ngày ra); Theo số lượng = nhập tay. Chỉ `DIEN`, `NUOC` được tính theo chỉ số; không thể ngưng áp dụng, xóa, đổi mã hay cách tính của 2 dịch vụ này.
9. **Đổi đơn giá dịch vụ** có hiệu lực ngay từ hôm nay (`NgayApDung` = ngày đổi) cho các hóa đơn lập sau; đổi giá phòng/loại phòng không ảnh hưởng hợp đồng đang hiệu lực. Gia hạn hợp đồng có thể đổi `GiaThue`, áp dụng cho hóa đơn lập sau.
10. **Kết thúc hợp đồng**: ngày trả phòng ≤ hôm nay và ≥ ngày bắt đầu. Trang kết thúc kiểm tra kỳ của tháng trả phòng và kỳ liền trước: thiếu chỉ số/hóa đơn thì cảnh báo kèm link. *Hoàn cọc dự kiến = tiền cọc − công nợ* (âm nghĩa là khách cần trả thêm), được ghi vào `GhiChu` của hợp đồng.
11. **Hủy hợp đồng** (Admin) chỉ khi chưa có hóa đơn (không tính hóa đơn đã hủy); những người còn ở được ghi ngày ra = hôm nay.
12. **Người đại diện** không ghi ngày ra riêng được (phải kết thúc hợp đồng). Một khách đã ra khỏi một hợp đồng không được thêm lại vào chính hợp đồng đó (khóa chính kép `MaHopDong, MaKhachThue`).
13. **Tiền đã trả / còn nợ của một khách** (trang khách và tra cứu) tính trên các hợp đồng mà khách là **người đại diện** – người chịu trách nhiệm thanh toán.
14. **Số ngày phòng đã trống** tính từ `NgayTraPhong` gần nhất của hợp đồng đã kết thúc; phòng chưa từng có hợp đồng kết thúc ghi "Chưa từng cho thuê".
15. **Doanh thu**: *Phát sinh theo kỳ hóa đơn* lấy từ `vw_DoanhThuThang`; *Thực thu theo ngày thanh toán* lấy từ `ThanhToan` theo `NgayThanhToan`. Hai số này khác nhau khi khách trả trễ/trả trước.

**Không sửa schema**: dự án dùng nguyên `Database/QuanLyNhaTro.sql` (không thêm bảng/cột, không Migrations, không `EnsureCreated()`).

---

## 6. Sơ đồ ERD

```mermaid
erDiagram
    TaiKhoan {
        int MaTaiKhoan PK
        varchar TenDangNhap UK
        varchar MatKhauHash
        nvarchar HoTen
        varchar VaiTro
        bit TrangThai
    }
    LoaiPhong ||--o{ Phong : "có"
    LoaiPhong {
        int MaLoaiPhong PK
        nvarchar TenLoaiPhong UK
        decimal DienTich
        int SoNguoiToiDa
        decimal GiaThueMacDinh
    }
    Phong {
        int MaPhong PK
        nvarchar TenPhong UK
        int MaLoaiPhong FK
        int Tang
        decimal GiaThue
        varchar TrangThai
    }
    KhachThue {
        int MaKhachThue PK
        nvarchar HoTen
        date NgaySinh
        varchar CCCD UK
        varchar SoDienThoai
    }
    Phong ||--o{ HopDong : "được thuê"
    KhachThue ||--o{ HopDong : "đại diện"
    HopDong {
        int MaHopDong PK
        varchar SoHopDong UK
        int MaPhong FK
        int MaKhachDaiDien FK
        date NgayBatDau
        date NgayKetThuc
        decimal GiaThue
        decimal TienCoc
        int SoNguoiO
        varchar TrangThai
        date NgayTraPhong
    }
    HopDong ||--o{ HopDong_KhachThue : "người ở"
    KhachThue ||--o{ HopDong_KhachThue : "ở trong"
    HopDong_KhachThue {
        int MaHopDong PK,FK
        int MaKhachThue PK,FK
        bit LaNguoiDaiDien
        date NgayVao
        date NgayRa
    }
    DichVu {
        int MaDichVu PK
        varchar MaCode UK
        nvarchar TenDichVu
        decimal DonGia
        varchar CachTinh
        bit DangApDung
    }
    DichVu ||--o{ LichSuGiaDichVu : "đổi giá"
    LichSuGiaDichVu {
        int MaLichSu PK
        int MaDichVu FK
        decimal GiaCu
        decimal GiaMoi
        date NgayApDung
    }
    HopDong ||--o{ HopDong_DichVu : "đăng ký"
    DichVu ||--o{ HopDong_DichVu : "được đăng ký"
    HopDong_DichVu {
        int MaHopDong PK,FK
        int MaDichVu PK,FK
        int SoLuong
    }
    Phong ||--o{ ChiSoDienNuoc : "ghi chỉ số"
    ChiSoDienNuoc {
        int MaChiSo PK
        int MaPhong FK
        int Thang
        int Nam
        int ChiSoDienCu
        int ChiSoDienMoi
        int ChiSoNuocCu
        int ChiSoNuocMoi
    }
    HopDong ||--o{ HoaDon : "lập"
    Phong ||--o{ HoaDon : "của"
    HoaDon {
        int MaHoaDon PK
        varchar SoHoaDon UK
        int MaHopDong FK
        int MaPhong FK
        int Thang
        int Nam
        decimal TongTien
        decimal DaThanhToan
        varchar TrangThai
    }
    HoaDon ||--|{ ChiTietHoaDon : "gồm"
    DichVu |o--o{ ChiTietHoaDon : "tham chiếu"
    ChiTietHoaDon {
        int MaChiTiet PK
        int MaHoaDon FK
        varchar LoaiKhoan
        int MaDichVu FK
        int SoLuong
        decimal DonGia
        decimal ThanhTien
    }
    HoaDon ||--o{ ThanhToan : "thu"
    ThanhToan {
        int MaThanhToan PK
        int MaHoaDon FK
        date NgayThanhToan
        decimal SoTien
        varchar PhuongThuc
    }
```

Ngoài ra có 3 view được map thành keyless entity: `vw_TinhTrangPhong`, `vw_CongNo`, `vw_DoanhThuThang`.

---

## 7. Cấu trúc thư mục

```
QuanLyNhaTro.sln
Database/
  QuanLyNhaTro.sql            Script tạo DB + dữ liệu mẫu
Tests/
  KiemThuChapNhan.ps1         Kiểm thử chấp nhận tự động (65 điểm)
QuanLyNhaTro/
  Program.cs                  Cấu hình DI, EF Core, Cookie Auth, trang lỗi
  appsettings.json            Chuỗi kết nối, thông tin nhà trọ
  Controllers/                TaiKhoan, Home, LoaiPhong, Phong, KhachThue, HopDong, DichVu,
                              ChiSo, HoaDon, ThanhToan, CongNo, TraCuu, ThongKe
  Data/QuanLyNhaTroContext.cs DbContext + Fluent API (khóa kép, quan hệ, decimal(18,0), 3 view)
  Models/Entities/            Entity đặt đúng tên bảng/cột trong DB
  Models/ViewModels/          ViewModel cho từng màn hình
  Services/                   Interface + implementation (đăng ký DI trong Program.cs):
                              PhongService, KhachThueService, HopDongService, DichVuService,
                              ChiSoService, HoaDonService, ThanhToanService, ThongKeService,
                              TaiKhoanService, TruyVanChung, KetQua
  Helpers/                    HangSo (trạng thái + nhãn + màu badge), DinhDang (tiền vi-VN, ngày,
                              băm mật khẩu), DocSo (số → chữ), PhanTrang (15 dòng/trang), XuatExcel
  Views/                      Razor views; Shared/_Layout.cshtml có sidebar + tên/vai trò người dùng
  wwwroot/                    site.css, site.js (hộp xác nhận modal dùng chung), lib/ (Bootstrap, Bootstrap Icons,
                              Chart.js, jQuery)
```

### Ghi chú kỹ thuật

- Controller mỏng, nghiệp vụ trong Services; truy vấn chỉ đọc dùng `AsNoTracking()`; nghiệp vụ ghi nhiều bảng dùng `BeginTransactionAsync`.
- Validation 2 lớp: DataAnnotations trên ViewModel + kiểm tra nghiệp vụ trong Service (trả lỗi về `ModelState`/`TempData`).
- Mọi POST có `[ValidateAntiForgeryToken]`; thao tác xóa/hủy dùng modal Bootstrap xác nhận (`data-confirm` trên form).
- Cột kiểu `date` được map sang `DateTime` với `HasColumnType("date")`.
- Model binding dùng InvariantCulture (để `input type="number"` gửi số đúng); mọi hiển thị tiền/ngày tự định dạng theo vi-VN (`3.097.500 ₫`, `dd/MM/yyyy`).
- Trang lỗi thân thiện (`/Home/Error`), trang 404 và trang 403 *Không có quyền truy cập*.
