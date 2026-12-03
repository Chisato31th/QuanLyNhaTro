using Microsoft.EntityFrameworkCore;
using QuanLyNhaTro.Models.Entities;

namespace QuanLyNhaTro.Data;

/// <summary>
/// DbContext theo kiểu Database-First: database được tạo từ Database/QuanLyNhaTro.sql.
/// Không dùng Migrations, không gọi EnsureCreated().
/// </summary>
public class QuanLyNhaTroContext : DbContext
{
    public QuanLyNhaTroContext(DbContextOptions<QuanLyNhaTroContext> options) : base(options) { }

    public DbSet<TaiKhoan> TaiKhoans => Set<TaiKhoan>();
    public DbSet<LoaiPhong> LoaiPhongs => Set<LoaiPhong>();
    public DbSet<Phong> Phongs => Set<Phong>();
    public DbSet<KhachThue> KhachThues => Set<KhachThue>();
    public DbSet<HopDong> HopDongs => Set<HopDong>();
    public DbSet<HopDong_KhachThue> HopDong_KhachThues => Set<HopDong_KhachThue>();
    public DbSet<DichVu> DichVus => Set<DichVu>();
    public DbSet<LichSuGiaDichVu> LichSuGiaDichVus => Set<LichSuGiaDichVu>();
    public DbSet<HopDong_DichVu> HopDong_DichVus => Set<HopDong_DichVu>();
    public DbSet<ChiSoDienNuoc> ChiSoDienNuocs => Set<ChiSoDienNuoc>();
    public DbSet<HoaDon> HoaDons => Set<HoaDon>();
    public DbSet<ChiTietHoaDon> ChiTietHoaDons => Set<ChiTietHoaDon>();
    public DbSet<ThanhToan> ThanhToans => Set<ThanhToan>();

    public DbSet<vw_TinhTrangPhong> vw_TinhTrangPhongs => Set<vw_TinhTrangPhong>();
    public DbSet<vw_CongNo> vw_CongNos => Set<vw_CongNo>();
    public DbSet<vw_DoanhThuThang> vw_DoanhThuThangs => Set<vw_DoanhThuThang>();

    protected override void OnModelCreating(ModelBuilder mb)
    {
        // ---------- TaiKhoan ----------
        mb.Entity<TaiKhoan>(e =>
        {
            e.ToTable("TaiKhoan");
            e.HasKey(x => x.MaTaiKhoan);
            e.Property(x => x.TenDangNhap).HasMaxLength(50).IsUnicode(false);
            e.Property(x => x.MatKhauHash).HasMaxLength(64).IsUnicode(false);
            e.Property(x => x.HoTen).HasMaxLength(100);
            e.Property(x => x.VaiTro).HasMaxLength(20).IsUnicode(false);
            e.Property(x => x.NgayTao).HasColumnType("datetime2");
            e.HasIndex(x => x.TenDangNhap).IsUnique();
        });

        // ---------- LoaiPhong ----------
        mb.Entity<LoaiPhong>(e =>
        {
            e.ToTable("LoaiPhong");
            e.HasKey(x => x.MaLoaiPhong);
            e.Property(x => x.TenLoaiPhong).HasMaxLength(100);
            e.Property(x => x.DienTich).HasColumnType("decimal(5,1)");
            e.Property(x => x.GiaThueMacDinh).HasColumnType("decimal(18,0)");
            e.Property(x => x.MoTa).HasMaxLength(500);
        });

        // ---------- Phong ----------
        mb.Entity<Phong>(e =>
        {
            e.ToTable("Phong");
            e.HasKey(x => x.MaPhong);
            e.Property(x => x.TenPhong).HasMaxLength(20);
            e.Property(x => x.GiaThue).HasColumnType("decimal(18,0)");
            e.Property(x => x.TrangThai).HasMaxLength(20).IsUnicode(false);
            e.Property(x => x.GhiChu).HasMaxLength(500);
            e.HasOne(x => x.LoaiPhong).WithMany(x => x.Phongs)
                .HasForeignKey(x => x.MaLoaiPhong).OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("FK_Phong_LoaiPhong");
        });

        // ---------- KhachThue ----------
        mb.Entity<KhachThue>(e =>
        {
            e.ToTable("KhachThue");
            e.HasKey(x => x.MaKhachThue);
            e.Property(x => x.HoTen).HasMaxLength(100);
            e.Property(x => x.NgaySinh).HasColumnType("date");
            e.Property(x => x.GioiTinh).HasMaxLength(10);
            e.Property(x => x.CCCD).HasMaxLength(12).IsUnicode(false);
            e.Property(x => x.SoDienThoai).HasMaxLength(10).IsUnicode(false);
            e.Property(x => x.Email).HasMaxLength(100).IsUnicode(false);
            e.Property(x => x.QueQuan).HasMaxLength(200);
            e.Property(x => x.NgheNghiep).HasMaxLength(100);
            e.Property(x => x.GhiChu).HasMaxLength(500);
            e.Property(x => x.NgayTao).HasColumnType("datetime2");
        });

        // ---------- HopDong ----------
        mb.Entity<HopDong>(e =>
        {
            e.ToTable("HopDong");
            e.HasKey(x => x.MaHopDong);
            e.Property(x => x.SoHopDong).HasMaxLength(20).IsUnicode(false);
            e.Property(x => x.NgayLap).HasColumnType("date");
            e.Property(x => x.NgayBatDau).HasColumnType("date");
            e.Property(x => x.NgayKetThuc).HasColumnType("date");
            e.Property(x => x.NgayTraPhong).HasColumnType("date");
            e.Property(x => x.GiaThue).HasColumnType("decimal(18,0)");
            e.Property(x => x.TienCoc).HasColumnType("decimal(18,0)");
            e.Property(x => x.TrangThai).HasMaxLength(20).IsUnicode(false);
            e.Property(x => x.GhiChu).HasMaxLength(500);
            e.HasOne(x => x.Phong).WithMany(x => x.HopDongs)
                .HasForeignKey(x => x.MaPhong).OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("FK_HopDong_Phong");
            e.HasOne(x => x.KhachDaiDien).WithMany(x => x.HopDongDaiDiens)
                .HasForeignKey(x => x.MaKhachDaiDien).OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("FK_HopDong_KhachThue");
        });

        // ---------- HopDong_KhachThue (khóa kép) ----------
        mb.Entity<HopDong_KhachThue>(e =>
        {
            e.ToTable("HopDong_KhachThue");
            e.HasKey(x => new { x.MaHopDong, x.MaKhachThue }).HasName("PK_HopDong_KhachThue");
            e.Property(x => x.NgayVao).HasColumnType("date");
            e.Property(x => x.NgayRa).HasColumnType("date");
            e.HasOne(x => x.HopDong).WithMany(x => x.HopDong_KhachThues)
                .HasForeignKey(x => x.MaHopDong).OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("FK_HDKT_HopDong");
            e.HasOne(x => x.KhachThue).WithMany(x => x.HopDong_KhachThues)
                .HasForeignKey(x => x.MaKhachThue).OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("FK_HDKT_KhachThue");
        });

        // ---------- DichVu ----------
        mb.Entity<DichVu>(e =>
        {
            e.ToTable("DichVu");
            e.HasKey(x => x.MaDichVu);
            e.Property(x => x.MaCode).HasMaxLength(20).IsUnicode(false);
            e.Property(x => x.TenDichVu).HasMaxLength(100);
            e.Property(x => x.DonViTinh).HasMaxLength(30);
            e.Property(x => x.DonGia).HasColumnType("decimal(18,0)");
            e.Property(x => x.CachTinh).HasMaxLength(20).IsUnicode(false);
            e.Property(x => x.MoTa).HasMaxLength(300);
            e.HasIndex(x => x.MaCode).IsUnique();
        });

        // ---------- LichSuGiaDichVu ----------
        mb.Entity<LichSuGiaDichVu>(e =>
        {
            e.ToTable("LichSuGiaDichVu");
            e.HasKey(x => x.MaLichSu);
            e.Property(x => x.GiaCu).HasColumnType("decimal(18,0)");
            e.Property(x => x.GiaMoi).HasColumnType("decimal(18,0)");
            e.Property(x => x.NgayApDung).HasColumnType("date");
            e.Property(x => x.NguoiCapNhat).HasMaxLength(100);
            e.Property(x => x.GhiChu).HasMaxLength(300);
            e.HasOne(x => x.DichVu).WithMany(x => x.LichSuGiaDichVus)
                .HasForeignKey(x => x.MaDichVu).OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("FK_LSG_DichVu");
        });

        // ---------- HopDong_DichVu (khóa kép) ----------
        mb.Entity<HopDong_DichVu>(e =>
        {
            e.ToTable("HopDong_DichVu");
            e.HasKey(x => new { x.MaHopDong, x.MaDichVu }).HasName("PK_HopDong_DichVu");
            e.HasOne(x => x.HopDong).WithMany(x => x.HopDong_DichVus)
                .HasForeignKey(x => x.MaHopDong).OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("FK_HDDV_HopDong");
            e.HasOne(x => x.DichVu).WithMany(x => x.HopDong_DichVus)
                .HasForeignKey(x => x.MaDichVu).OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("FK_HDDV_DichVu");
        });

        // ---------- ChiSoDienNuoc ----------
        mb.Entity<ChiSoDienNuoc>(e =>
        {
            e.ToTable("ChiSoDienNuoc");
            e.HasKey(x => x.MaChiSo);
            e.Property(x => x.NgayGhi).HasColumnType("date");
            e.Property(x => x.NguoiGhi).HasMaxLength(100);
            e.Property(x => x.GhiChu).HasMaxLength(300);
            e.HasIndex(x => new { x.MaPhong, x.Nam, x.Thang }).IsUnique();
            e.HasOne(x => x.Phong).WithMany(x => x.ChiSoDienNuocs)
                .HasForeignKey(x => x.MaPhong).OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("FK_ChiSo_Phong");
        });

        // ---------- HoaDon ----------
        mb.Entity<HoaDon>(e =>
        {
            e.ToTable("HoaDon");
            e.HasKey(x => x.MaHoaDon);
            e.Property(x => x.SoHoaDon).HasMaxLength(30).IsUnicode(false);
            e.Property(x => x.NgayLap).HasColumnType("date");
            e.Property(x => x.HanThanhToan).HasColumnType("date");
            e.Property(x => x.TienPhong).HasColumnType("decimal(18,0)");
            e.Property(x => x.TienDien).HasColumnType("decimal(18,0)");
            e.Property(x => x.TienNuoc).HasColumnType("decimal(18,0)");
            e.Property(x => x.TienDichVu).HasColumnType("decimal(18,0)");
            e.Property(x => x.GiamTru).HasColumnType("decimal(18,0)");
            e.Property(x => x.TongTien).HasColumnType("decimal(18,0)");
            e.Property(x => x.DaThanhToan).HasColumnType("decimal(18,0)");
            e.Property(x => x.TrangThai).HasMaxLength(20).IsUnicode(false);
            e.Property(x => x.GhiChu).HasMaxLength(500);
            e.HasIndex(x => x.SoHoaDon).IsUnique();
            e.HasOne(x => x.HopDong).WithMany(x => x.HoaDons)
                .HasForeignKey(x => x.MaHopDong).OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("FK_HoaDon_HopDong");
            e.HasOne(x => x.Phong).WithMany(x => x.HoaDons)
                .HasForeignKey(x => x.MaPhong).OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("FK_HoaDon_Phong");
        });

        // ---------- ChiTietHoaDon ----------
        mb.Entity<ChiTietHoaDon>(e =>
        {
            e.ToTable("ChiTietHoaDon");
            e.HasKey(x => x.MaChiTiet);
            e.Property(x => x.LoaiKhoan).HasMaxLength(20).IsUnicode(false);
            e.Property(x => x.NoiDung).HasMaxLength(200);
            e.Property(x => x.DonGia).HasColumnType("decimal(18,0)");
            e.Property(x => x.ThanhTien).HasColumnType("decimal(18,0)");
            e.HasOne(x => x.HoaDon).WithMany(x => x.ChiTietHoaDons)
                .HasForeignKey(x => x.MaHoaDon).OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("FK_CTHD_HoaDon");
            e.HasOne(x => x.DichVu).WithMany(x => x.ChiTietHoaDons)
                .HasForeignKey(x => x.MaDichVu).OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("FK_CTHD_DichVu");
        });

        // ---------- ThanhToan ----------
        mb.Entity<ThanhToan>(e =>
        {
            e.ToTable("ThanhToan");
            e.HasKey(x => x.MaThanhToan);
            e.Property(x => x.NgayThanhToan).HasColumnType("date");
            e.Property(x => x.SoTien).HasColumnType("decimal(18,0)");
            e.Property(x => x.PhuongThuc).HasMaxLength(20).IsUnicode(false);
            e.Property(x => x.NguoiThu).HasMaxLength(100);
            e.Property(x => x.GhiChu).HasMaxLength(300);
            e.HasOne(x => x.HoaDon).WithMany(x => x.ThanhToans)
                .HasForeignKey(x => x.MaHoaDon).OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("FK_ThanhToan_HoaDon");
        });

        // ---------- 3 VIEW (keyless) ----------
        mb.Entity<vw_TinhTrangPhong>(e =>
        {
            e.HasNoKey().ToView("vw_TinhTrangPhong");
            e.Property(x => x.DienTich).HasColumnType("decimal(5,1)");
            e.Property(x => x.GiaThue).HasColumnType("decimal(18,0)");
            e.Property(x => x.NgayBatDau).HasColumnType("date");
            e.Property(x => x.NgayKetThuc).HasColumnType("date");
        });

        mb.Entity<vw_CongNo>(e =>
        {
            e.HasNoKey().ToView("vw_CongNo");
            e.Property(x => x.TongTien).HasColumnType("decimal(18,0)");
            e.Property(x => x.DaThanhToan).HasColumnType("decimal(18,0)");
            e.Property(x => x.ConNo).HasColumnType("decimal(18,0)");
            e.Property(x => x.HanThanhToan).HasColumnType("date");
        });

        mb.Entity<vw_DoanhThuThang>(e =>
        {
            e.HasNoKey().ToView("vw_DoanhThuThang");
            e.Property(x => x.TienPhong).HasColumnType("decimal(38,0)");
            e.Property(x => x.TienDien).HasColumnType("decimal(38,0)");
            e.Property(x => x.TienNuoc).HasColumnType("decimal(38,0)");
            e.Property(x => x.TienDichVu).HasColumnType("decimal(38,0)");
            e.Property(x => x.GiamTru).HasColumnType("decimal(38,0)");
            e.Property(x => x.TongPhaiThu).HasColumnType("decimal(38,0)");
            e.Property(x => x.DaThu).HasColumnType("decimal(38,0)");
            e.Property(x => x.ConNo).HasColumnType("decimal(38,0)");
        });
    }
}
