using Microsoft.EntityFrameworkCore;
using QuanLySuCoMayTinh.Models;

namespace QuanLySuCoMayTinh.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) 
            : base(options) { }

        // Khai báo toàn bộ 9 bảng dữ liệu gốc
        public DbSet<User> Users { get; set; }
        public DbSet<KhachHang> KhachHangs { get; set; }
        public DbSet<ThietBi> ThietBis { get; set; }
        public DbSet<TrieuChung> TrieuChungs { get; set; }
        public DbSet<MaLoi> MaLois { get; set; }
        public DbSet<TrieuChungLoi> TrieuChungLois { get; set; }
        public DbSet<GiaiPhap> GiaiPhaps { get; set; }
        public DbSet<PhieuTiepNhan> PhieuTiepNhans { get; set; }
        public DbSet<ChiTietSuaChua> ChiTietSuaChuas { get; set; }

        // 5 bảng mở rộng - 3NF hoàn chỉnh
        public DbSet<LinhKien> LinhKiens { get; set; }
        public DbSet<SuDungLinhKien> SuDungLinhKiens { get; set; }
        public DbSet<HinhAnhSuCo> HinhAnhSuCos { get; set; }
        public DbSet<ChiTietLoi> ChiTietLois { get; set; }
        public DbSet<DanhGiaDichVu> DanhGiaDichVus { get; set; }

        // Bảng dữ liệu AI Hybrid
        public DbSet<LichSuChanDoan> LichSuChanDoans { get; set; }
        public DbSet<LichSuChanDoanTrieuChung> LichSuChanDoanTrieuChungs { get; set; }
        public DbSet<MLModelInfo> MLModelInfos { get; set; }
        public DbSet<AITrainingJob> AITrainingJobs { get; set; }
        public DbSet<ModelActivationLog> ModelActivationLogs { get; set; }
        public DbSet<QuanLySuCoMayTinh.Models.ML.AITestCase> AITestCases { get; set; }
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            // ERD V2: preserve base CLR APIs; rename relational columns only.
            modelBuilder.Entity<User>().ToTable("NGUOI_DUNG");
            modelBuilder.Entity<User>().Property(x => x.USERID).HasColumnName("MaNguoiDung");
            modelBuilder.Entity<User>().Property(x => x.Username).HasColumnName("TenDangNhap");
            modelBuilder.Entity<User>().Property(x => x.Password_Hash).HasColumnName("MatKhauBam");
            modelBuilder.Entity<User>().Property(x => x.FullName).HasColumnName("HoTen");
            modelBuilder.Entity<User>().Property(x => x.Role).HasColumnName("VaiTro");
            modelBuilder.Entity<User>().Property(x => x.Status).HasColumnName("TrangThaiHoatDong");
            modelBuilder.Entity<KhachHang>().Property(x => x.SDT).HasColumnName("SoDienThoai");
            modelBuilder.Entity<ThietBi>().Property(x => x.MaTB).HasColumnName("MaThietBi");
            modelBuilder.Entity<ThietBi>().Property(x => x.TenTB).HasColumnName("TenThietBi");
            modelBuilder.Entity<TrieuChung>().Property(x => x.MaTC).HasColumnName("MaTrieuChung");
            modelBuilder.Entity<TrieuChung>().Property(x => x.TenTC).HasColumnName("TenTrieuChung");
            modelBuilder.Entity<MaLoi>().Property(x => x.MaLoiID).HasColumnName("MaLoi");
            modelBuilder.Entity<MaLoi>().Property(x => x.Status).HasColumnName("TrangThaiSuDung");
            modelBuilder.Entity<GiaiPhap>().Property(x => x.MaGP).HasColumnName("MaGiaiPhap");
            modelBuilder.Entity<GiaiPhap>().Property(x => x.NoiDungStepByStep).HasColumnName("NoiDungTungBuoc");
            modelBuilder.Entity<GiaiPhap>().Property(x => x.Status).HasColumnName("TrangThaiSuDung");
            modelBuilder.Entity<PhieuTiepNhan>().Property(x => x.MaTB).HasColumnName("MaThietBi");
            modelBuilder.Entity<PhieuTiepNhan>().Property(x => x.MaUser_KTV).HasColumnName("MaNguoiDung");
            modelBuilder.Entity<PhieuTiepNhan>().Property(x => x.NgayTra_DK).HasColumnName("NgayTraDuKien");
            modelBuilder.Entity<ChiTietSuaChua>().Property(x => x.MaCT).HasColumnName("MaPhieuSuaChua");
            modelBuilder.Entity<LinhKien>().Property(x => x.MaLK).HasColumnName("MaLinhKien");
            modelBuilder.Entity<LinhKien>().Property(x => x.TenLK).HasColumnName("TenLinhKien");
            modelBuilder.Entity<LinhKien>().Property(x => x.LoaiLK).HasColumnName("LoaiLinhKien");
            modelBuilder.Entity<LinhKien>().Property(x => x.CoTrangThai).HasColumnName("TrangThaiSuDung");
            modelBuilder.Entity<HinhAnhSuCo>().Property(x => x.MaHA).HasColumnName("MaHinhAnh");
            modelBuilder.Entity<DanhGiaDichVu>().Property(x => x.MaDG).HasColumnName("MaDanhGia");
            modelBuilder.Entity<DanhGiaDichVu>().Property(x => x.NgayDG).HasColumnName("NgayDanhGia");
            modelBuilder.Entity<TrieuChungLoi>().Property(x => x.MaTC).HasColumnName("MaTrieuChung");
            modelBuilder.Entity<SuDungLinhKien>().Property(x => x.MaCT).HasColumnName("MaPhieuSuaChua");
            modelBuilder.Entity<SuDungLinhKien>().Property(x => x.MaLK).HasColumnName("MaLinhKien");
            modelBuilder.Entity<LichSuChanDoanTrieuChung>().HasKey(x => new { x.MaLichSuChanDoan, x.MaTrieuChung });
            modelBuilder.Entity<MLModelInfo>().Property(x => x.LoaiBaiToan).HasDefaultValue("CHAN_DOAN_TRIEU_CHUNG_MA_LOI");
            modelBuilder.Entity<LichSuChanDoan>().Property(x => x.TrangThaiXacMinh).HasDefaultValue("Chưa xác minh");
            modelBuilder.Entity<LichSuChanDoan>().HasOne(x => x.NguoiDungXacMinh).WithMany().HasForeignKey(x => x.MaNguoiDungXacMinh).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<LichSuChanDoan>().HasOne(x => x.MoHinh).WithMany().HasForeignKey(x => x.MaMoHinh).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<LichSuChanDoan>().HasOne(x => x.LoiRule).WithMany().HasForeignKey(x => x.MaLoiRule).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<LichSuChanDoan>().HasOne(x => x.LoiAITop1).WithMany().HasForeignKey(x => x.MaLoiAITop1).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<LichSuChanDoan>().HasOne(x => x.LoiAITop2).WithMany().HasForeignKey(x => x.MaLoiAITop2).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<LichSuChanDoan>().HasOne(x => x.LoiAITop3).WithMany().HasForeignKey(x => x.MaLoiAITop3).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<LichSuChanDoan>().HasOne(x => x.LoiThucTe).WithMany().HasForeignKey(x => x.MaLoiThucTe).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<AITrainingJob>().HasOne(x => x.NguoiDung).WithMany().HasForeignKey(x => x.MaNguoiDung).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<ModelActivationLog>().HasOne(x => x.MoHinh).WithMany().HasForeignKey(x => x.MaMoHinh).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<ModelActivationLog>().HasOne(x => x.NguoiDung).WithMany().HasForeignKey(x => x.MaNguoiDung).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<QuanLySuCoMayTinh.Models.ML.AITestCase>().HasOne(x => x.MoHinh).WithMany().HasForeignKey(x => x.MaMoHinh).OnDelete(DeleteBehavior.Restrict);

            // ==========================================
            // PHẦN 1: CẤU HÌNH RÀNG BUỘC (FLUENT API)
            // ==========================================

            // 1. Ràng buộc Unique
            modelBuilder.Entity<User>().HasIndex(u => u.Username).IsUnique();
            modelBuilder.Entity<KhachHang>().HasIndex(k => k.SDT).IsUnique();

            // 2. Cấu hình Khóa chính kép cho bảng trung gian TRIEU_CHUNG_LOI
            modelBuilder.Entity<TrieuChungLoi>()
                .HasKey(tl => new { tl.MaTC, tl.MaLoi });

            modelBuilder.Entity<TrieuChungLoi>()
                .HasOne(tl => tl.TrieuChung)
                .WithMany(tc => tc.TrieuChungLois)
                .HasForeignKey(tl => tl.MaTC);

            modelBuilder.Entity<TrieuChungLoi>()
                .HasOne(tl => tl.MaLoiNavigation)
                .WithMany(ml => ml.TrieuChungLois)
                .HasForeignKey(tl => tl.MaLoi);

            // 3. Ép kiểu dữ liệu chuẩn xác cho tiền tệ (Tránh sai số kế toán)
            modelBuilder.Entity<ChiTietSuaChua>()
                .Property(c => c.ChiPhi)
                .HasColumnType("decimal(18,0)");

            // 4. Ngăn chặn Cascade Delete (Bảo toàn dữ liệu lịch sử quan trọng)
            modelBuilder.Entity<PhieuTiepNhan>()
                .HasOne(p => p.User_KTV)
                .WithMany(u => u.PhieuTiepNhans)
                .HasForeignKey(p => p.MaUser_KTV)
                .OnDelete(DeleteBehavior.Restrict);

            // ==========================================
            // PHẦN 1B: CẤU HÌNH 5 MODELS MỚI
            // ==========================================

            // 5. Composite Key cho bảng SU_DUNG_LINH_KIEN
            modelBuilder.Entity<SuDungLinhKien>()
                .HasKey(s => new { s.MaCT, s.MaLK });

            modelBuilder.Entity<SuDungLinhKien>()
                .Property(s => s.DonGiaXuat)
                .HasColumnType("decimal(18,0)");

            modelBuilder.Entity<SuDungLinhKien>()
                .HasOne(s => s.ChiTietSuaChua)
                .WithMany(c => c.SuDungLinhKiens)
                .HasForeignKey(s => s.MaCT)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<SuDungLinhKien>()
                .HasOne(s => s.LinhKien)
                .WithMany(lk => lk.SuDungLinhKiens)
                .HasForeignKey(s => s.MaLK)
                .OnDelete(DeleteBehavior.Restrict); // Không xóa linh kiện nếu đã dùng

            // 6. Quan hệ 1:1 giữa DanhGiaDichVu và PhieuTiepNhan
            modelBuilder.Entity<DanhGiaDichVu>()
                .HasOne(d => d.PhieuTiepNhan)
                .WithOne(p => p.DanhGiaDichVu)
                .HasForeignKey<DanhGiaDichVu>(d => d.MaPhieu)
                .OnDelete(DeleteBehavior.Cascade);

            // Đảm bảo mỗi phiếu chỉ có 1 đánh giá duy nhất (unique constraint)
            modelBuilder.Entity<DanhGiaDichVu>()
                .HasIndex(d => d.MaPhieu)
                .IsUnique();

            // 8. HinhAnhSuCo - cascade khi xóa phiếu
            modelBuilder.Entity<HinhAnhSuCo>()
                .HasOne(h => h.PhieuTiepNhan)
                .WithMany(p => p.HinhAnhSuCos)
                .HasForeignKey(h => h.MaPhieu)
                .OnDelete(DeleteBehavior.Cascade);

            // 9. Decimal type cho LinhKien.DonGia
            modelBuilder.Entity<LinhKien>()
                .Property(lk => lk.DonGia)
                .HasColumnType("decimal(18,0)");


            modelBuilder.Entity<ChiTietLoi>().HasKey(x => new {x.MaPhieu,x.MaLoi});
            modelBuilder.Entity<ChiTietLoi>().HasOne(x=>x.PhieuTiepNhan).WithMany(x=>x.ChiTietLois).HasForeignKey(x=>x.MaPhieu).OnDelete(DeleteBehavior.Cascade);
            modelBuilder.Entity<ChiTietLoi>().HasOne(x=>x.MaLoiNavigation).WithMany(x=>x.ChiTietLois).HasForeignKey(x=>x.MaLoi).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<ChiTietLoi>().HasOne(x=>x.GiaiPhap).WithMany(x=>x.ChiTietLois).HasForeignKey(x=>x.MaGiaiPhap).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Entity<PhieuTiepNhan>().HasOne(x=>x.KhachHang).WithMany(x=>x.PhieuTiepNhans).HasForeignKey(x=>x.SoDienThoai).OnDelete(DeleteBehavior.Restrict);
            modelBuilder.Ignore<LichSuTrangThai>();
        }
    }
}
