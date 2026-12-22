using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace QuanLySuCoMayTinh.Models
{
    [Table("PHIEU_TIEP_NHAN")]
    public class PhieuTiepNhan
    {
        [Key]
        public int MaPhieu { get; set; }

        [Required]
        public int MaTB { get; set; }

        [Required]
        public int MaUser_KTV { get; set; }

        [Required]
        public DateTime NgayNhan { get; set; }

        public DateTime? NgayTra_DK { get; set; }

        [Required, StringLength(50)]
        public string TrangThai { get; set; }

        [Required, StringLength(15)] public string SoDienThoai { get; set; } = "";
        [ForeignKey(nameof(SoDienThoai))] public virtual KhachHang? KhachHang { get; set; }
        public virtual ICollection<ChiTietLoi> ChiTietLois { get; set; } = new List<ChiTietLoi>();
        // Read-only compatibility for old display components; never used in EF queries.
        [NotMapped] public int? MaLoi_CD => ChiTietLois.OrderBy(x => x.MaLoi).Select(x => (int?)x.MaLoi).FirstOrDefault();

        public string? GhiChuNoiBo { get; set; }

        public string? MoTaSuCo { get; set; }
        [StringLength(100)] public string? PhanLoaiYeuCau { get; set; }
        [StringLength(30)] public string? MucDoUuTien { get; set; }
        [StringLength(30)] public string? MucDoUuTienDeXuat { get; set; }

        [ForeignKey("MaTB")]
        public virtual ThietBi? ThietBi { get; set; }

        [ForeignKey("MaUser_KTV")]
        public virtual User? User_KTV { get; set; }

        [NotMapped] public MaLoi? MaLoiNavigation => ChiTietLois.OrderBy(x => x.MaLoi).FirstOrDefault()?.MaLoiNavigation;

        public virtual ICollection<ChiTietSuaChua> ChiTietSuaChuas { get; set; } = new List<ChiTietSuaChua>();
        public virtual ICollection<HinhAnhSuCo> HinhAnhSuCos { get; set; } = new List<HinhAnhSuCo>();

        public virtual DanhGiaDichVu? DanhGiaDichVu { get; set; }
    }
}