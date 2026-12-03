/* =====================================================================
   CƠ SỞ DỮ LIỆU MẪU - ĐỀ TÀI 5: HỆ THỐNG QUẢN LÝ NHÀ TRỌ
   Hệ quản trị : SQL Server 2016+ hoặc SQL Server Express LocalDB
   Cách chạy   : mở bằng SSMS rồi bấm Execute (F5), hoặc dòng lệnh:
                 sqlcmd -S "(localdb)\MSSQLLocalDB" -f 65001 -i QuanLyNhaTro.sql
   Tài khoản   : admin    / admin123     (Chủ nhà - Admin)
                 nhanvien / nhanvien123  (Nhân viên quản lý)
   Dữ liệu mẫu : 12 phòng, 14 khách thuê, 10 hợp đồng (8 hiệu lực, 2 đã kết thúc),
                 chỉ số điện nước kỳ 8, 9, 10/2026; hóa đơn kỳ 8, 9/2026;
                 kỳ 10/2026 đã có chỉ số nhưng CHƯA lập hóa đơn (để demo chức năng lập hóa đơn).
   ===================================================================== */
USE master;
GO
IF DB_ID(N'QuanLyNhaTro') IS NOT NULL
BEGIN
    ALTER DATABASE QuanLyNhaTro SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE QuanLyNhaTro;
END
GO
CREATE DATABASE QuanLyNhaTro COLLATE Vietnamese_100_CI_AS;
GO
USE QuanLyNhaTro;
GO
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;   -- bắt buộc vì có filtered index (sqlcmd mặc định OFF)
GO

/* =====================================================================
   1. BẢNG
   ===================================================================== */

-- Tài khoản đăng nhập (chủ nhà / nhân viên)
CREATE TABLE TaiKhoan (
    MaTaiKhoan    INT IDENTITY(1,1) PRIMARY KEY,
    TenDangNhap   VARCHAR(50)   NOT NULL CONSTRAINT UQ_TaiKhoan_TenDangNhap UNIQUE,
    MatKhauHash   VARCHAR(64)   NOT NULL,          -- SHA-256, HEX in hoa
    HoTen         NVARCHAR(100) NOT NULL,
    VaiTro        VARCHAR(20)   NOT NULL CONSTRAINT CK_TaiKhoan_VaiTro CHECK (VaiTro IN ('Admin', 'NhanVien')),
    TrangThai     BIT           NOT NULL CONSTRAINT DF_TaiKhoan_TrangThai DEFAULT 1,   -- 1: hoạt động, 0: khóa
    NgayTao       DATETIME2     NOT NULL CONSTRAINT DF_TaiKhoan_NgayTao DEFAULT SYSDATETIME()
);

-- Loại phòng
CREATE TABLE LoaiPhong (
    MaLoaiPhong     INT IDENTITY(1,1) PRIMARY KEY,
    TenLoaiPhong    NVARCHAR(100) NOT NULL CONSTRAINT UQ_LoaiPhong_Ten UNIQUE,
    DienTich        DECIMAL(5,1)  NOT NULL CONSTRAINT CK_LoaiPhong_DienTich CHECK (DienTich > 0),
    SoNguoiToiDa    INT           NOT NULL CONSTRAINT CK_LoaiPhong_SoNguoi CHECK (SoNguoiToiDa > 0),
    GiaThueMacDinh  DECIMAL(18,0) NOT NULL CONSTRAINT CK_LoaiPhong_Gia CHECK (GiaThueMacDinh >= 0),
    MoTa            NVARCHAR(500) NULL
);

-- Phòng
CREATE TABLE Phong (
    MaPhong      INT IDENTITY(1,1) PRIMARY KEY,
    TenPhong     NVARCHAR(20)  NOT NULL CONSTRAINT UQ_Phong_TenPhong UNIQUE,
    MaLoaiPhong  INT           NOT NULL CONSTRAINT FK_Phong_LoaiPhong REFERENCES LoaiPhong(MaLoaiPhong),
    Tang         INT           NOT NULL CONSTRAINT CK_Phong_Tang CHECK (Tang >= 0),
    GiaThue      DECIMAL(18,0) NOT NULL CONSTRAINT CK_Phong_GiaThue CHECK (GiaThue >= 0),
    TrangThai    VARCHAR(20)   NOT NULL CONSTRAINT DF_Phong_TrangThai DEFAULT 'Trong'
                 CONSTRAINT CK_Phong_TrangThai CHECK (TrangThai IN ('Trong', 'DangThue', 'BaoTri')),
    GhiChu       NVARCHAR(500) NULL
);

-- Khách thuê
CREATE TABLE KhachThue (
    MaKhachThue  INT IDENTITY(1,1) PRIMARY KEY,
    HoTen        NVARCHAR(100) NOT NULL,
    NgaySinh     DATE          NULL,
    GioiTinh     NVARCHAR(10)  NULL CONSTRAINT CK_KhachThue_GioiTinh CHECK (GioiTinh IN (N'Nam', N'Nữ', N'Khác')),
    CCCD         VARCHAR(12)   NOT NULL CONSTRAINT UQ_KhachThue_CCCD UNIQUE
                 CONSTRAINT CK_KhachThue_CCCD CHECK (LEN(CCCD) = 12 AND CCCD NOT LIKE '%[^0-9]%'),
    SoDienThoai  VARCHAR(10)   NOT NULL
                 CONSTRAINT CK_KhachThue_SDT CHECK (LEN(SoDienThoai) = 10 AND SoDienThoai LIKE '0%' AND SoDienThoai NOT LIKE '%[^0-9]%'),
    Email        VARCHAR(100)  NULL,
    QueQuan      NVARCHAR(200) NULL,
    NgheNghiep   NVARCHAR(100) NULL,
    GhiChu       NVARCHAR(500) NULL,
    NgayTao      DATETIME2     NOT NULL CONSTRAINT DF_KhachThue_NgayTao DEFAULT SYSDATETIME()
);
CREATE INDEX IX_KhachThue_HoTen ON KhachThue(HoTen);

-- Hợp đồng thuê phòng
CREATE TABLE HopDong (
    MaHopDong        INT IDENTITY(1,1) PRIMARY KEY,
    SoHopDong        VARCHAR(20)   NOT NULL CONSTRAINT UQ_HopDong_SoHopDong UNIQUE,   -- HDTP-001
    MaPhong          INT           NOT NULL CONSTRAINT FK_HopDong_Phong REFERENCES Phong(MaPhong),
    MaKhachDaiDien   INT           NOT NULL CONSTRAINT FK_HopDong_KhachThue REFERENCES KhachThue(MaKhachThue),
    NgayLap          DATE          NOT NULL,
    NgayBatDau       DATE          NOT NULL,
    NgayKetThuc      DATE          NOT NULL,
    GiaThue          DECIMAL(18,0) NOT NULL CONSTRAINT CK_HopDong_GiaThue CHECK (GiaThue >= 0),
    TienCoc          DECIMAL(18,0) NOT NULL CONSTRAINT DF_HopDong_TienCoc DEFAULT 0 CONSTRAINT CK_HopDong_TienCoc CHECK (TienCoc >= 0),
    SoNguoiO         INT           NOT NULL CONSTRAINT CK_HopDong_SoNguoiO CHECK (SoNguoiO > 0),
    ChiSoDienBanDau  INT           NOT NULL CONSTRAINT DF_HopDong_CSDien DEFAULT 0,
    ChiSoNuocBanDau  INT           NOT NULL CONSTRAINT DF_HopDong_CSNuoc DEFAULT 0,
    TrangThai        VARCHAR(20)   NOT NULL CONSTRAINT DF_HopDong_TrangThai DEFAULT 'HieuLuc'
                     CONSTRAINT CK_HopDong_TrangThai CHECK (TrangThai IN ('HieuLuc', 'DaKetThuc', 'DaHuy')),
    NgayTraPhong     DATE          NULL,
    GhiChu           NVARCHAR(500) NULL,
    CONSTRAINT CK_HopDong_Ngay CHECK (NgayKetThuc > NgayBatDau)
);
-- Mỗi phòng chỉ có tối đa 1 hợp đồng hiệu lực
CREATE UNIQUE INDEX UX_HopDong_PhongHieuLuc ON HopDong(MaPhong) WHERE TrangThai = 'HieuLuc';

-- Người ở trong hợp đồng (đại diện + ở cùng) -> phục vụ tra cứu lịch sử thuê
CREATE TABLE HopDong_KhachThue (
    MaHopDong       INT  NOT NULL CONSTRAINT FK_HDKT_HopDong REFERENCES HopDong(MaHopDong),
    MaKhachThue     INT  NOT NULL CONSTRAINT FK_HDKT_KhachThue REFERENCES KhachThue(MaKhachThue),
    LaNguoiDaiDien  BIT  NOT NULL CONSTRAINT DF_HDKT_DaiDien DEFAULT 0,
    NgayVao         DATE NOT NULL,
    NgayRa          DATE NULL,
    CONSTRAINT PK_HopDong_KhachThue PRIMARY KEY (MaHopDong, MaKhachThue),
    CONSTRAINT CK_HDKT_Ngay CHECK (NgayRa IS NULL OR NgayRa >= NgayVao)
);

-- Dịch vụ & đơn giá (Điện, nước tính theo chỉ số; các dịch vụ khác tính theo số lượng)
CREATE TABLE DichVu (
    MaDichVu    INT IDENTITY(1,1) PRIMARY KEY,
    MaCode      VARCHAR(20)   NOT NULL CONSTRAINT UQ_DichVu_MaCode UNIQUE,   -- DIEN, NUOC, INTERNET...
    TenDichVu   NVARCHAR(100) NOT NULL,
    DonViTinh   NVARCHAR(30)  NOT NULL,
    DonGia      DECIMAL(18,0) NOT NULL CONSTRAINT CK_DichVu_DonGia CHECK (DonGia >= 0),
    CachTinh    VARCHAR(20)   NOT NULL
                CONSTRAINT CK_DichVu_CachTinh CHECK (CachTinh IN ('TheoChiSo', 'TheoPhong', 'TheoNguoi', 'TheoSoLuong')),
    DangApDung  BIT           NOT NULL CONSTRAINT DF_DichVu_DangApDung DEFAULT 1,
    MoTa        NVARCHAR(300) NULL
);

-- Lịch sử thay đổi đơn giá dịch vụ
CREATE TABLE LichSuGiaDichVu (
    MaLichSu      INT IDENTITY(1,1) PRIMARY KEY,
    MaDichVu      INT           NOT NULL CONSTRAINT FK_LSG_DichVu REFERENCES DichVu(MaDichVu),
    GiaCu         DECIMAL(18,0) NOT NULL,
    GiaMoi        DECIMAL(18,0) NOT NULL,
    NgayApDung    DATE          NOT NULL,
    NguoiCapNhat  NVARCHAR(100) NULL,
    GhiChu        NVARCHAR(300) NULL
);

-- Dịch vụ mà từng hợp đồng đăng ký sử dụng (không gồm điện, nước - luôn áp dụng)
CREATE TABLE HopDong_DichVu (
    MaHopDong  INT NOT NULL CONSTRAINT FK_HDDV_HopDong REFERENCES HopDong(MaHopDong),
    MaDichVu   INT NOT NULL CONSTRAINT FK_HDDV_DichVu REFERENCES DichVu(MaDichVu),
    SoLuong    INT NOT NULL CONSTRAINT DF_HDDV_SoLuong DEFAULT 1 CONSTRAINT CK_HDDV_SoLuong CHECK (SoLuong > 0),
    CONSTRAINT PK_HopDong_DichVu PRIMARY KEY (MaHopDong, MaDichVu)
);

-- Chỉ số điện nước theo kỳ (tháng/năm) của từng phòng
CREATE TABLE ChiSoDienNuoc (
    MaChiSo       INT IDENTITY(1,1) PRIMARY KEY,
    MaPhong       INT           NOT NULL CONSTRAINT FK_ChiSo_Phong REFERENCES Phong(MaPhong),
    Thang         INT           NOT NULL CONSTRAINT CK_ChiSo_Thang CHECK (Thang BETWEEN 1 AND 12),
    Nam           INT           NOT NULL CONSTRAINT CK_ChiSo_Nam CHECK (Nam BETWEEN 2000 AND 2100),
    ChiSoDienCu   INT           NOT NULL,
    ChiSoDienMoi  INT           NOT NULL,
    ChiSoNuocCu   INT           NOT NULL,
    ChiSoNuocMoi  INT           NOT NULL,
    NgayGhi       DATE          NOT NULL,
    NguoiGhi      NVARCHAR(100) NULL,
    GhiChu        NVARCHAR(300) NULL,
    CONSTRAINT UQ_ChiSo_Phong_Ky UNIQUE (MaPhong, Nam, Thang),
    CONSTRAINT CK_ChiSo_Dien CHECK (ChiSoDienMoi >= ChiSoDienCu AND ChiSoDienCu >= 0),
    CONSTRAINT CK_ChiSo_Nuoc CHECK (ChiSoNuocMoi >= ChiSoNuocCu AND ChiSoNuocCu >= 0)
);

-- Hóa đơn tiền phòng hằng tháng
CREATE TABLE HoaDon (
    MaHoaDon      INT IDENTITY(1,1) PRIMARY KEY,
    SoHoaDon      VARCHAR(30)   NOT NULL CONSTRAINT UQ_HoaDon_SoHoaDon UNIQUE,   -- HD202610-P101
    MaHopDong     INT           NOT NULL CONSTRAINT FK_HoaDon_HopDong REFERENCES HopDong(MaHopDong),
    MaPhong       INT           NOT NULL CONSTRAINT FK_HoaDon_Phong REFERENCES Phong(MaPhong),
    Thang         INT           NOT NULL CONSTRAINT CK_HoaDon_Thang CHECK (Thang BETWEEN 1 AND 12),
    Nam           INT           NOT NULL,
    NgayLap       DATE          NOT NULL,
    HanThanhToan  DATE          NOT NULL,
    TienPhong     DECIMAL(18,0) NOT NULL CONSTRAINT DF_HoaDon_TienPhong  DEFAULT 0,
    TienDien      DECIMAL(18,0) NOT NULL CONSTRAINT DF_HoaDon_TienDien   DEFAULT 0,
    TienNuoc      DECIMAL(18,0) NOT NULL CONSTRAINT DF_HoaDon_TienNuoc   DEFAULT 0,
    TienDichVu    DECIMAL(18,0) NOT NULL CONSTRAINT DF_HoaDon_TienDichVu DEFAULT 0,
    GiamTru       DECIMAL(18,0) NOT NULL CONSTRAINT DF_HoaDon_GiamTru    DEFAULT 0 CONSTRAINT CK_HoaDon_GiamTru CHECK (GiamTru >= 0),
    TongTien      DECIMAL(18,0) NOT NULL CONSTRAINT DF_HoaDon_TongTien   DEFAULT 0,
    DaThanhToan   DECIMAL(18,0) NOT NULL CONSTRAINT DF_HoaDon_DaTT       DEFAULT 0,
    TrangThai     VARCHAR(20)   NOT NULL CONSTRAINT DF_HoaDon_TrangThai  DEFAULT 'ChuaThanhToan'
                  CONSTRAINT CK_HoaDon_TrangThai CHECK (TrangThai IN ('ChuaThanhToan', 'ThanhToanMotPhan', 'DaThanhToan', 'DaHuy')),
    GhiChu        NVARCHAR(500) NULL,
    CONSTRAINT CK_HoaDon_DaTT CHECK (DaThanhToan >= 0 AND DaThanhToan <= TongTien)
);
-- Không lập trùng hóa đơn cho cùng hợp đồng + kỳ (trừ hóa đơn đã hủy)
CREATE UNIQUE INDEX UX_HoaDon_HopDong_Ky ON HoaDon(MaHopDong, Nam, Thang)
    WHERE TrangThai IN ('ChuaThanhToan', 'ThanhToanMotPhan', 'DaThanhToan');
CREATE INDEX IX_HoaDon_Ky ON HoaDon(Nam, Thang);

-- Chi tiết hóa đơn (đơn giá được "chụp" tại thời điểm lập)
CREATE TABLE ChiTietHoaDon (
    MaChiTiet  INT IDENTITY(1,1) PRIMARY KEY,
    MaHoaDon   INT           NOT NULL CONSTRAINT FK_CTHD_HoaDon REFERENCES HoaDon(MaHoaDon) ON DELETE CASCADE,
    LoaiKhoan  VARCHAR(20)   NOT NULL CONSTRAINT CK_CTHD_LoaiKhoan CHECK (LoaiKhoan IN ('PHONG', 'DIEN', 'NUOC', 'DICHVU', 'KHAC')),
    MaDichVu   INT           NULL CONSTRAINT FK_CTHD_DichVu REFERENCES DichVu(MaDichVu),
    NoiDung    NVARCHAR(200) NOT NULL,
    SoLuong    INT           NOT NULL CONSTRAINT CK_CTHD_SoLuong CHECK (SoLuong >= 0),
    DonGia     DECIMAL(18,0) NOT NULL CONSTRAINT CK_CTHD_DonGia CHECK (DonGia >= 0),
    ThanhTien  DECIMAL(18,0) NOT NULL
);

-- Phiếu thu / thanh toán
CREATE TABLE ThanhToan (
    MaThanhToan    INT IDENTITY(1,1) PRIMARY KEY,
    MaHoaDon       INT           NOT NULL CONSTRAINT FK_ThanhToan_HoaDon REFERENCES HoaDon(MaHoaDon),
    NgayThanhToan  DATE          NOT NULL,
    SoTien         DECIMAL(18,0) NOT NULL CONSTRAINT CK_ThanhToan_SoTien CHECK (SoTien > 0),
    PhuongThuc     VARCHAR(20)   NOT NULL CONSTRAINT CK_ThanhToan_PhuongThuc CHECK (PhuongThuc IN ('TienMat', 'ChuyenKhoan')),
    NguoiThu       NVARCHAR(100) NULL,
    GhiChu         NVARCHAR(300) NULL
);
CREATE INDEX IX_ThanhToan_Ngay ON ThanhToan(NgayThanhToan);
GO

/* =====================================================================
   2. VIEW
   ===================================================================== */

-- Tình trạng hiện tại của từng phòng
CREATE VIEW vw_TinhTrangPhong AS
SELECT  p.MaPhong, p.TenPhong, p.Tang, lp.MaLoaiPhong, lp.TenLoaiPhong, lp.DienTich, lp.SoNguoiToiDa,
        p.GiaThue, p.TrangThai,
        hd.MaHopDong, hd.SoHopDong, kt.HoTen AS NguoiDaiDien, kt.SoDienThoai,
        hd.SoNguoiO, hd.NgayBatDau, hd.NgayKetThuc
FROM Phong p
JOIN LoaiPhong lp      ON lp.MaLoaiPhong = p.MaLoaiPhong
LEFT JOIN HopDong hd   ON hd.MaPhong = p.MaPhong AND hd.TrangThai = 'HieuLuc'
LEFT JOIN KhachThue kt ON kt.MaKhachThue = hd.MaKhachDaiDien;
GO

-- Công nợ: hóa đơn chưa thanh toán đủ
CREATE VIEW vw_CongNo AS
SELECT  h.MaHoaDon, h.SoHoaDon, h.Thang, h.Nam, h.MaPhong, p.TenPhong,
        hd.MaHopDong, hd.SoHopDong, kt.MaKhachThue, kt.HoTen AS NguoiDaiDien, kt.SoDienThoai,
        h.TongTien, h.DaThanhToan, h.TongTien - h.DaThanhToan AS ConNo,
        h.HanThanhToan,
        CASE WHEN h.HanThanhToan < CAST(GETDATE() AS DATE)
             THEN DATEDIFF(DAY, h.HanThanhToan, CAST(GETDATE() AS DATE)) ELSE 0 END AS SoNgayQuaHan
FROM HoaDon h
JOIN HopDong hd  ON hd.MaHopDong = h.MaHopDong
JOIN Phong p     ON p.MaPhong = h.MaPhong
JOIN KhachThue kt ON kt.MaKhachThue = hd.MaKhachDaiDien
WHERE h.TrangThai IN ('ChuaThanhToan', 'ThanhToanMotPhan');
GO

-- Doanh thu phát sinh theo kỳ hóa đơn
CREATE VIEW vw_DoanhThuThang AS
SELECT  h.Nam, h.Thang,
        COUNT(*)                        AS SoHoaDon,
        SUM(h.TienPhong)                AS TienPhong,
        SUM(h.TienDien)                 AS TienDien,
        SUM(h.TienNuoc)                 AS TienNuoc,
        SUM(h.TienDichVu)               AS TienDichVu,
        SUM(h.GiamTru)                  AS GiamTru,
        SUM(h.TongTien)                 AS TongPhaiThu,
        SUM(h.DaThanhToan)              AS DaThu,
        SUM(h.TongTien - h.DaThanhToan) AS ConNo
FROM HoaDon h
WHERE h.TrangThai <> 'DaHuy'
GROUP BY h.Nam, h.Thang;
GO

/* =====================================================================
   3. DỮ LIỆU MẪU
   ===================================================================== */

-- 3.1 Tài khoản (mật khẩu băm SHA-256, HEX in hoa)
INSERT INTO TaiKhoan (TenDangNhap, MatKhauHash, HoTen, VaiTro) VALUES
('admin',    CONVERT(VARCHAR(64), HASHBYTES('SHA2_256', 'admin123'), 2),    N'Trần Văn Chủ',       'Admin'),
('nhanvien', CONVERT(VARCHAR(64), HASHBYTES('SHA2_256', 'nhanvien123'), 2), N'Nguyễn Thị Quản Lý', 'NhanVien');

-- 3.2 Loại phòng
SET IDENTITY_INSERT LoaiPhong ON;
INSERT INTO LoaiPhong (MaLoaiPhong, TenLoaiPhong, DienTich, SoNguoiToiDa, GiaThueMacDinh, MoTa) VALUES
(1, N'Phòng đơn',          18.0, 2, 2500000, N'Toilet riêng, cửa sổ, quạt trần'),
(2, N'Phòng đôi',          25.0, 3, 3200000, N'Toilet riêng, máy lạnh, kệ bếp'),
(3, N'Phòng có gác lửng',  30.0, 4, 3800000, N'Gác lửng, máy lạnh, kệ bếp, máy nước nóng'),
(4, N'Phòng studio',       35.0, 4, 4500000, N'Ban công, máy lạnh, tủ lạnh, bếp từ, nội thất cơ bản');
SET IDENTITY_INSERT LoaiPhong OFF;

-- 3.3 Phòng: 8 đang thuê, 3 trống (P104, P204, P303), 1 bảo trì (P304)
SET IDENTITY_INSERT Phong ON;
INSERT INTO Phong (MaPhong, TenPhong, MaLoaiPhong, Tang, GiaThue, TrangThai, GhiChu) VALUES
( 1, N'P101', 1, 1, 2500000, 'DangThue', NULL),
( 2, N'P102', 1, 1, 2500000, 'DangThue', NULL),
( 3, N'P103', 2, 1, 3200000, 'DangThue', NULL),
( 4, N'P104', 2, 1, 3200000, 'Trong',    N'Đã dọn dẹp, sẵn sàng cho thuê'),
( 5, N'P201', 1, 2, 2500000, 'DangThue', NULL),
( 6, N'P202', 2, 2, 3200000, 'DangThue', NULL),
( 7, N'P203', 3, 2, 3800000, 'DangThue', NULL),
( 8, N'P204', 3, 2, 3800000, 'Trong',    NULL),
( 9, N'P301', 3, 3, 3800000, 'DangThue', NULL),
(10, N'P302', 4, 3, 4500000, 'DangThue', NULL),
(11, N'P303', 4, 3, 4500000, 'Trong',    N'Phòng mới hoàn thiện, chưa từng cho thuê'),
(12, N'P304', 2, 3, 3200000, 'BaoTri',   N'Đang sửa máy lạnh, dự kiến xong 25/11/2026');
SET IDENTITY_INSERT Phong OFF;

-- 3.4 Khách thuê
SET IDENTITY_INSERT KhachThue ON;
INSERT INTO KhachThue (MaKhachThue, HoTen, NgaySinh, GioiTinh, CCCD, SoDienThoai, Email, QueQuan, NgheNghiep) VALUES
( 1, N'Nguyễn Văn An',     '2002-03-15', N'Nam', '079202001234', '0901234567', 'an.nguyen@gmail.com',   N'Long An',    N'Sinh viên'),
( 2, N'Trần Thị Bình',     '2001-07-22', N'Nữ',  '079301002345', '0912345678', 'binh.tran@gmail.com',   N'Tiền Giang', N'Nhân viên văn phòng'),
( 3, N'Lê Hoàng Cường',    '1998-11-05', N'Nam', '052098003456', '0923456789', 'cuong.le@gmail.com',    N'Bình Định',  N'Kỹ sư phần mềm'),
( 4, N'Phạm Thị Dung',     '2003-01-30', N'Nữ',  '080303004567', '0934567890', NULL,                    N'Bến Tre',    N'Sinh viên'),
( 5, N'Hoàng Minh Đức',    '1995-09-12', N'Nam', '038095005678', '0945678901', 'duc.hoang@gmail.com',   N'Thanh Hóa',  N'Tài xế công nghệ'),
( 6, N'Vũ Thị Hoa',        '1997-04-18', N'Nữ',  '036197006789', '0956789012', 'hoa.vu@gmail.com',      N'Nam Định',   N'Giáo viên'),
( 7, N'Đặng Quốc Huy',     '2000-12-01', N'Nam', '075200007890', '0967890123', NULL,                    N'Đồng Nai',   N'Nhân viên bán hàng'),
( 8, N'Bùi Thị Lan',       '2000-06-25', N'Nữ',  '075300008901', '0978901234', 'lan.bui@gmail.com',     N'Đồng Nai',   N'Kế toán'),
( 9, N'Đỗ Thanh Long',     '1993-08-08', N'Nam', '001093009012', '0989012345', 'long.do@gmail.com',     N'Hà Nội',     N'Kinh doanh tự do'),
(10, N'Ngô Thị Mai',       '1994-02-14', N'Nữ',  '001194000123', '0990123456', 'mai.ngo@gmail.com',     N'Hà Nội',     N'Nhân viên ngân hàng'),
(11, N'Trịnh Văn Nam',     '1999-10-10', N'Nam', '045099001357', '0381234567', NULL,                    N'Quảng Trị',  N'Thợ điện'),
(12, N'Lý Thị Oanh',       '2002-05-05', N'Nữ',  '094302002468', '0392345678', 'oanh.ly@gmail.com',     N'Sóc Trăng',  N'Sinh viên'),
(13, N'Phan Văn Phúc',     '1996-03-03', N'Nam', '049096003579', '0703456789', 'phuc.phan@gmail.com',   N'Quảng Nam',  N'Đầu bếp'),
(14, N'Châu Ngọc Quyên',   '2001-09-09', N'Nữ',  '087301004680', '0774567890', NULL,                    N'Đồng Tháp',  N'Nhân viên spa');
SET IDENTITY_INSERT KhachThue OFF;

-- 3.5 Dịch vụ & đơn giá
SET IDENTITY_INSERT DichVu ON;
INSERT INTO DichVu (MaDichVu, MaCode, TenDichVu, DonViTinh, DonGia, CachTinh, DangApDung, MoTa) VALUES
(1, 'DIEN',       N'Điện',              N'kWh',          3500,   'TheoChiSo',   1, N'Tính theo chỉ số công tơ'),
(2, 'NUOC',       N'Nước',              N'm³',           20000,  'TheoChiSo',   1, N'Tính theo chỉ số đồng hồ nước'),
(3, 'INTERNET',   N'Internet/Wifi',     N'phòng/tháng',  100000, 'TheoPhong',   1, N'Cáp quang 100Mbps'),
(4, 'RAC',        N'Vệ sinh - rác',     N'người/tháng',  20000,  'TheoNguoi',   1, NULL),
(5, 'XEMAY',      N'Gửi xe máy',        N'xe/tháng',     100000, 'TheoSoLuong', 1, N'Bãi xe tầng trệt có camera'),
(6, 'MAYGIAT',    N'Máy giặt chung',    N'người/tháng',  50000,  'TheoNguoi',   1, N'Khu giặt sân thượng'),
(7, 'TRUYENHINH', N'Truyền hình cáp',   N'phòng/tháng',  80000,  'TheoPhong',   0, N'Ngưng cung cấp từ 01/2026');
SET IDENTITY_INSERT DichVu OFF;

INSERT INTO LichSuGiaDichVu (MaDichVu, GiaCu, GiaMoi, NgayApDung, NguoiCapNhat, GhiChu) VALUES
(5, 80000, 100000, '2026-01-01', N'Trần Văn Chủ', N'Tăng phí gửi xe do lắp thêm camera'),
(1, 3000,  3500,   '2026-07-01', N'Trần Văn Chủ', N'Điều chỉnh theo giá điện bậc thang mới');

-- 3.6 Hợp đồng (8 hiệu lực, 2 đã kết thúc)
SET IDENTITY_INSERT HopDong ON;
INSERT INTO HopDong (MaHopDong, SoHopDong, MaPhong, MaKhachDaiDien, NgayLap, NgayBatDau, NgayKetThuc,
                     GiaThue, TienCoc, SoNguoiO, ChiSoDienBanDau, ChiSoNuocBanDau, TrangThai, NgayTraPhong, GhiChu) VALUES
( 1, 'HDTP-001',  1,  1, '2026-01-03', '2026-01-05', '2026-12-31', 2500000, 2500000, 1, 1100, 280, 'HieuLuc',   NULL, NULL),
( 2, 'HDTP-002',  2,  2, '2025-11-28', '2025-12-01', '2026-11-30', 2500000, 2500000, 2, 1050, 330, 'HieuLuc',   NULL, N'Sắp hết hạn - cần liên hệ gia hạn'),
( 3, 'HDTP-003',  3,  3, '2026-02-25', '2026-03-01', '2027-02-28', 3200000, 3200000, 1,  500, 170, 'HieuLuc',   NULL, NULL),
( 4, 'HDTP-004',  5,  5, '2026-05-28', '2026-06-01', '2027-05-31', 2500000, 2500000, 1,  300, 100, 'HieuLuc',   NULL, NULL),
( 5, 'HDTP-005',  6,  7, '2026-02-10', '2026-02-15', '2027-02-14', 3200000, 3200000, 2, 1000, 290, 'HieuLuc',   NULL, NULL),
( 6, 'HDTP-006',  7,  9, '2025-10-28', '2025-11-01', '2026-12-15', 3700000, 3700000, 2, 1200, 480, 'HieuLuc',   NULL, N'Giảm 100.000đ/tháng do thuê dài hạn'),
( 7, 'HDTP-007',  9, 11, '2026-03-27', '2026-04-01', '2027-03-31', 3800000, 3800000, 2,  250, 115, 'HieuLuc',   NULL, NULL),
( 8, 'HDTP-008', 10,  6, '2026-06-25', '2026-07-01', '2027-06-30', 4500000, 4500000, 2,  290,  68, 'HieuLuc',   NULL, NULL),
( 9, 'HDTP-009',  4, 12, '2025-08-28', '2025-09-01', '2026-08-31', 3200000, 3200000, 1, 1200, 330, 'DaKetThuc', '2026-08-31', N'Hết hạn, đã hoàn cọc đủ'),
(10, 'HDTP-010',  8, 13, '2025-09-28', '2025-10-01', '2026-09-30', 3800000, 3800000, 1,  700, 200, 'DaKetThuc', '2026-03-31', N'Trả phòng trước hạn, chuyển sang ở cùng phòng P301');
SET IDENTITY_INSERT HopDong OFF;

-- 3.7 Người ở theo hợp đồng
INSERT INTO HopDong_KhachThue (MaHopDong, MaKhachThue, LaNguoiDaiDien, NgayVao, NgayRa) VALUES
( 1,  1, 1, '2026-01-05', NULL),
( 2,  2, 1, '2025-12-01', NULL),
( 2,  4, 0, '2025-12-01', NULL),
( 3,  3, 1, '2026-03-01', NULL),
( 4,  5, 1, '2026-06-01', NULL),
( 5,  7, 1, '2026-02-15', NULL),
( 5,  8, 0, '2026-02-15', NULL),
( 6,  9, 1, '2025-11-01', NULL),
( 6, 10, 0, '2025-11-01', NULL),
( 7, 11, 1, '2026-04-01', NULL),
( 7, 13, 0, '2026-04-01', NULL),
( 8,  6, 1, '2026-07-01', NULL),
( 8, 14, 0, '2026-08-15', NULL),
( 9, 12, 1, '2025-09-01', '2026-08-31'),
(10, 13, 1, '2025-10-01', '2026-03-31');

-- 3.8 Dịch vụ đăng ký theo hợp đồng (3: Internet, 4: Rác, 5: Gửi xe, 6: Máy giặt)
INSERT INTO HopDong_DichVu (MaHopDong, MaDichVu, SoLuong) VALUES
( 1, 3, 1), ( 1, 4, 1), ( 1, 5, 1),
( 2, 3, 1), ( 2, 4, 2), ( 2, 5, 1), ( 2, 6, 2),
( 3, 3, 1), ( 3, 4, 1), ( 3, 5, 1),
( 4, 3, 1), ( 4, 4, 1), ( 4, 5, 1),
( 5, 3, 1), ( 5, 4, 2), ( 5, 5, 2),
( 6, 3, 1), ( 6, 4, 2), ( 6, 5, 1), ( 6, 6, 2),
( 7, 3, 1), ( 7, 4, 2), ( 7, 5, 2),
( 8, 3, 1), ( 8, 4, 2), ( 8, 5, 1),
( 9, 3, 1), ( 9, 4, 1), ( 9, 5, 1),
(10, 3, 1), (10, 4, 1), (10, 5, 1);

-- 3.9 Chỉ số điện nước kỳ 8, 9, 10/2026 (ghi vào ngày 01 của tháng kế tiếp)
INSERT INTO ChiSoDienNuoc (MaPhong, Thang, Nam, ChiSoDienCu, ChiSoDienMoi, ChiSoNuocCu, ChiSoNuocMoi, NgayGhi, NguoiGhi) VALUES
-- P101
( 1,  8, 2026, 1520, 1605, 310, 314, '2026-09-01', N'Nguyễn Thị Quản Lý'),
( 1,  9, 2026, 1605, 1697, 314, 319, '2026-10-01', N'Nguyễn Thị Quản Lý'),
( 1, 10, 2026, 1697, 1775, 319, 323, '2026-11-01', N'Nguyễn Thị Quản Lý'),
-- P102
( 2,  8, 2026, 2310, 2460, 455, 463, '2026-09-01', N'Nguyễn Thị Quản Lý'),
( 2,  9, 2026, 2460, 2622, 463, 472, '2026-10-01', N'Nguyễn Thị Quản Lý'),
( 2, 10, 2026, 2622, 2762, 472, 480, '2026-11-01', N'Nguyễn Thị Quản Lý'),
-- P103
( 3,  8, 2026,  980, 1090, 205, 210, '2026-09-01', N'Nguyễn Thị Quản Lý'),
( 3,  9, 2026, 1090, 1195, 210, 215, '2026-10-01', N'Nguyễn Thị Quản Lý'),
( 3, 10, 2026, 1195, 1293, 215, 221, '2026-11-01', N'Nguyễn Thị Quản Lý'),
-- P104 (hợp đồng HDTP-009 kết thúc 31/08/2026)
( 4,  8, 2026, 1840, 1902, 390, 394, '2026-08-31', N'Trần Văn Chủ'),
-- P201
( 5,  8, 2026,  640,  735, 120, 124, '2026-09-01', N'Nguyễn Thị Quản Lý'),
( 5,  9, 2026,  735,  836, 124, 129, '2026-10-01', N'Nguyễn Thị Quản Lý'),
( 5, 10, 2026,  836,  924, 129, 133, '2026-11-01', N'Nguyễn Thị Quản Lý'),
-- P202
( 6,  8, 2026, 1755, 1925, 342, 351, '2026-09-01', N'Nguyễn Thị Quản Lý'),
( 6,  9, 2026, 1925, 2107, 351, 361, '2026-10-01', N'Nguyễn Thị Quản Lý'),
( 6, 10, 2026, 2107, 2272, 361, 370, '2026-11-01', N'Nguyễn Thị Quản Lý'),
-- P203
( 7,  8, 2026, 3120, 3315, 610, 620, '2026-09-01', N'Nguyễn Thị Quản Lý'),
( 7,  9, 2026, 3315, 3525, 620, 631, '2026-10-01', N'Nguyễn Thị Quản Lý'),
( 7, 10, 2026, 3525, 3705, 631, 641, '2026-11-01', N'Nguyễn Thị Quản Lý'),
-- P301
( 9,  8, 2026,  860, 1020, 150, 159, '2026-09-01', N'Nguyễn Thị Quản Lý'),
( 9,  9, 2026, 1020, 1195, 159, 169, '2026-10-01', N'Nguyễn Thị Quản Lý'),
( 9, 10, 2026, 1195, 1345, 169, 177, '2026-11-01', N'Nguyễn Thị Quản Lý'),
-- P302
(10,  8, 2026,  420,  560,  75,  83, '2026-09-01', N'Nguyễn Thị Quản Lý'),
(10,  9, 2026,  560,  715,  83,  92, '2026-10-01', N'Nguyễn Thị Quản Lý'),
(10, 10, 2026,  715,  847,  92,  99, '2026-11-01', N'Nguyễn Thị Quản Lý');

-- 3.10 Lập hóa đơn kỳ 8 và 9/2026 (tính tự động từ chỉ số + đơn giá để số liệu luôn khớp)
INSERT INTO HoaDon (SoHoaDon, MaHopDong, MaPhong, Thang, Nam, NgayLap, HanThanhToan, TrangThai)
SELECT  'HD' + CAST(cs.Nam AS VARCHAR(4)) + RIGHT('0' + CAST(cs.Thang AS VARCHAR(2)), 2) + '-' + CAST(p.TenPhong AS VARCHAR(20)),
        hd.MaHopDong, hd.MaPhong, cs.Thang, cs.Nam,
        DATEADD(DAY, 1, DATEADD(MONTH, 1, DATEFROMPARTS(cs.Nam, cs.Thang, 1))),   -- ngày 02 tháng sau
        DATEADD(DAY, 9, DATEADD(MONTH, 1, DATEFROMPARTS(cs.Nam, cs.Thang, 1))),   -- hạn: ngày 10 tháng sau
        'ChuaThanhToan'
FROM ChiSoDienNuoc cs
JOIN Phong p    ON p.MaPhong = cs.MaPhong
JOIN HopDong hd ON hd.MaPhong = cs.MaPhong
               AND hd.TrangThai <> 'DaHuy'
               AND hd.NgayBatDau <= EOMONTH(DATEFROMPARTS(cs.Nam, cs.Thang, 1))
               AND (hd.NgayTraPhong IS NULL OR hd.NgayTraPhong >= DATEFROMPARTS(cs.Nam, cs.Thang, 1))
WHERE cs.Nam = 2026 AND cs.Thang IN (8, 9);

-- Chi tiết: tiền phòng
INSERT INTO ChiTietHoaDon (MaHoaDon, LoaiKhoan, MaDichVu, NoiDung, SoLuong, DonGia, ThanhTien)
SELECT h.MaHoaDon, 'PHONG', NULL,
       N'Tiền phòng tháng ' + CAST(h.Thang AS NVARCHAR(2)) + N'/' + CAST(h.Nam AS NVARCHAR(4)),
       1, hd.GiaThue, hd.GiaThue
FROM HoaDon h JOIN HopDong hd ON hd.MaHopDong = h.MaHopDong;

-- Chi tiết: tiền điện
INSERT INTO ChiTietHoaDon (MaHoaDon, LoaiKhoan, MaDichVu, NoiDung, SoLuong, DonGia, ThanhTien)
SELECT h.MaHoaDon, 'DIEN', dv.MaDichVu,
       N'Tiền điện (CS cũ ' + CAST(cs.ChiSoDienCu AS NVARCHAR(10)) + N' - CS mới ' + CAST(cs.ChiSoDienMoi AS NVARCHAR(10)) + N')',
       cs.ChiSoDienMoi - cs.ChiSoDienCu, dv.DonGia, (cs.ChiSoDienMoi - cs.ChiSoDienCu) * dv.DonGia
FROM HoaDon h
JOIN ChiSoDienNuoc cs ON cs.MaPhong = h.MaPhong AND cs.Thang = h.Thang AND cs.Nam = h.Nam
CROSS JOIN DichVu dv
WHERE dv.MaCode = 'DIEN';

-- Chi tiết: tiền nước
INSERT INTO ChiTietHoaDon (MaHoaDon, LoaiKhoan, MaDichVu, NoiDung, SoLuong, DonGia, ThanhTien)
SELECT h.MaHoaDon, 'NUOC', dv.MaDichVu,
       N'Tiền nước (CS cũ ' + CAST(cs.ChiSoNuocCu AS NVARCHAR(10)) + N' - CS mới ' + CAST(cs.ChiSoNuocMoi AS NVARCHAR(10)) + N')',
       cs.ChiSoNuocMoi - cs.ChiSoNuocCu, dv.DonGia, (cs.ChiSoNuocMoi - cs.ChiSoNuocCu) * dv.DonGia
FROM HoaDon h
JOIN ChiSoDienNuoc cs ON cs.MaPhong = h.MaPhong AND cs.Thang = h.Thang AND cs.Nam = h.Nam
CROSS JOIN DichVu dv
WHERE dv.MaCode = 'NUOC';

-- Chi tiết: các dịch vụ khác đã đăng ký và đang áp dụng
INSERT INTO ChiTietHoaDon (MaHoaDon, LoaiKhoan, MaDichVu, NoiDung, SoLuong, DonGia, ThanhTien)
SELECT h.MaHoaDon, 'DICHVU', dv.MaDichVu, dv.TenDichVu, hdv.SoLuong, dv.DonGia, hdv.SoLuong * dv.DonGia
FROM HoaDon h
JOIN HopDong_DichVu hdv ON hdv.MaHopDong = h.MaHopDong
JOIN DichVu dv          ON dv.MaDichVu = hdv.MaDichVu
WHERE dv.CachTinh <> 'TheoChiSo' AND dv.DangApDung = 1;

-- Ví dụ giảm trừ: P103 kỳ 9 được giảm 50.000đ
UPDATE HoaDon SET GiamTru = 50000, GhiChu = N'Giảm 50.000đ do cúp nước 2 ngày'
WHERE MaHopDong = 3 AND Thang = 9 AND Nam = 2026;

-- Cộng tổng tiền hóa đơn
UPDATE h SET
    TienPhong  = x.TienPhong,
    TienDien   = x.TienDien,
    TienNuoc   = x.TienNuoc,
    TienDichVu = x.TienDichVu,
    TongTien   = x.Tong - h.GiamTru
FROM HoaDon h
JOIN (SELECT MaHoaDon,
             SUM(CASE WHEN LoaiKhoan = 'PHONG' THEN ThanhTien ELSE 0 END)             AS TienPhong,
             SUM(CASE WHEN LoaiKhoan = 'DIEN'  THEN ThanhTien ELSE 0 END)             AS TienDien,
             SUM(CASE WHEN LoaiKhoan = 'NUOC'  THEN ThanhTien ELSE 0 END)             AS TienNuoc,
             SUM(CASE WHEN LoaiKhoan IN ('DICHVU', 'KHAC') THEN ThanhTien ELSE 0 END) AS TienDichVu,
             SUM(ThanhTien)                                                           AS Tong
      FROM ChiTietHoaDon GROUP BY MaHoaDon) x ON x.MaHoaDon = h.MaHoaDon;

-- 3.11 Thanh toán
-- Kỳ 8: tất cả trả đủ, riêng HDTP-004 (P201) mới trả 2.000.000đ
INSERT INTO ThanhToan (MaHoaDon, NgayThanhToan, SoTien, PhuongThuc, NguoiThu, GhiChu)
SELECT h.MaHoaDon, DATEADD(DAY, h.MaHopDong % 6, CAST('2026-09-03' AS DATE)), h.TongTien,
       CASE WHEN h.MaHopDong % 2 = 0 THEN 'TienMat' ELSE 'ChuyenKhoan' END, N'Trần Văn Chủ', NULL
FROM HoaDon h WHERE h.Nam = 2026 AND h.Thang = 8 AND h.MaHopDong <> 4;

INSERT INTO ThanhToan (MaHoaDon, NgayThanhToan, SoTien, PhuongThuc, NguoiThu, GhiChu)
SELECT MaHoaDon, '2026-09-08', 2000000, 'TienMat', N'Nguyễn Thị Quản Lý', N'Khách hẹn trả phần còn lại vào kỳ sau'
FROM HoaDon WHERE MaHopDong = 4 AND Thang = 8 AND Nam = 2026;

-- Kỳ 9: HDTP-001, 003, 005, 007, 008 trả đủ; HDTP-002 trả 1 phần; HDTP-004, 006 chưa trả
INSERT INTO ThanhToan (MaHoaDon, NgayThanhToan, SoTien, PhuongThuc, NguoiThu, GhiChu)
SELECT h.MaHoaDon, DATEADD(DAY, h.MaHopDong % 6, CAST('2026-10-03' AS DATE)), h.TongTien,
       CASE WHEN h.MaHopDong % 2 = 0 THEN 'TienMat' ELSE 'ChuyenKhoan' END, N'Trần Văn Chủ', NULL
FROM HoaDon h WHERE h.Nam = 2026 AND h.Thang = 9 AND h.MaHopDong IN (1, 3, 5, 7, 8);

INSERT INTO ThanhToan (MaHoaDon, NgayThanhToan, SoTien, PhuongThuc, NguoiThu, GhiChu)
SELECT MaHoaDon, '2026-10-09', 1500000, 'ChuyenKhoan', N'Trần Văn Chủ', N'Chuyển khoản trước một phần'
FROM HoaDon WHERE MaHopDong = 2 AND Thang = 9 AND Nam = 2026;

-- Cập nhật số đã thanh toán và trạng thái hóa đơn
UPDATE h SET
    DaThanhToan = ISNULL(t.Tong, 0),
    TrangThai   = CASE WHEN ISNULL(t.Tong, 0) = 0       THEN 'ChuaThanhToan'
                       WHEN t.Tong >= h.TongTien        THEN 'DaThanhToan'
                       ELSE 'ThanhToanMotPhan' END
FROM HoaDon h
LEFT JOIN (SELECT MaHoaDon, SUM(SoTien) AS Tong FROM ThanhToan GROUP BY MaHoaDon) t ON t.MaHoaDon = h.MaHoaDon;
GO

/* =====================================================================
   4. KIỂM TRA NHANH (kết quả mong đợi ghi ở cột bên phải)
   ===================================================================== */
SELECT TrangThai, COUNT(*) AS SoPhong FROM Phong GROUP BY TrangThai;          -- DangThue 8, Trong 3, BaoTri 1
SELECT SoHoaDon, TongTien, DaThanhToan, TrangThai FROM HoaDon ORDER BY Nam, Thang, MaPhong;
SELECT COUNT(*) AS SoHoaDonNo, SUM(ConNo) AS TongCongNo FROM vw_CongNo;       -- 4 hóa đơn, 11.388.000
SELECT * FROM vw_DoanhThuThang ORDER BY Nam, Thang;
GO
