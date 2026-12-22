using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace QuanLySuCoMayTinh.Models
{
    [Table("LICH_SU_CHAN_DOAN")]
    public class LichSuChanDoan
    {
        [Key]
        public int MaLichSuChanDoan { get; set; }

        [Required]
        public int MaPhieu { get; set; }

        public int? MaLoiRule { get; set; }

        public int? MaLoiAITop1 { get; set; }
        public double? DoTinCayTop1 { get; set; }
        
        public int? MaLoiAITop2 { get; set; }
        public double? DoTinCayTop2 { get; set; }
        
        public int? MaLoiAITop3 { get; set; }
        public double? DoTinCayTop3 { get; set; }

        public QuanLySuCoMayTinh.Models.ML.TrainingDataSource NguonDuLieu { get; set; } = QuanLySuCoMayTinh.Models.ML.TrainingDataSource.UserHistory;

        public int? MaLoiThucTe { get; set; }

        [StringLength(255)]
        public string? TenLoiThucTeLuuTru { get; set; }

        [Required]
        public DateTime ThoiGian { get; set; }

        [Required, StringLength(30)] public string TrangThaiXacMinh { get; set; } = "Chưa xác minh";
        public DateTime? NgayXacMinh { get; set; }
        public int? MaNguoiDungXacMinh { get; set; }
        public int? MaMoHinh { get; set; }
        public virtual User? NguoiDungXacMinh { get; set; }
        public virtual MLModelInfo? MoHinh { get; set; }
        public virtual MaLoi? LoiRule { get; set; }
        public virtual MaLoi? LoiAITop1 { get; set; }
        public virtual MaLoi? LoiAITop2 { get; set; }
        public virtual MaLoi? LoiAITop3 { get; set; }
        public virtual MaLoi? LoiThucTe { get; set; }

        /// <summary>Hạng mục Đạt, có bằng chứng và được kiểm tra sau lần chẩn đoán này (R27).</summary>
        public bool CoCanCu(ChiTietSuaChua hangMuc) =>
            hangMuc.TrangThaiKiemTraLai == "Đạt" && !string.IsNullOrWhiteSpace(hangMuc.ThamChieuBangChungKiemTraLai) && hangMuc.ThoiGianKiemTraLai >= ThoiGian;

        /// <summary>Lý do chưa xác minh được nguyên nhân (R27), dùng chung cho nút trên giao diện và kiểm tra ở máy chủ; null khi đủ điều kiện.</summary>
        public (string Vi, string En)? LyDoChuaXacMinhDuoc(IEnumerable<ChiTietSuaChua> hangMuc)
        {
            var ds = hangMuc.ToList();
            if (ds.Count == 0) return ("Phiếu chưa có hạng mục sửa chữa để kiểm tra lại.", "This ticket has no repair item to retest.");
            if (ds.Any(x => x.TrangThaiKiemTraLai == "Không đạt")) return ("Còn hạng mục kiểm tra lại không đạt.", "A repair item failed its retest.");
            if (!ds.Any(CoCanCu)) return ("Cần ít nhất một hạng mục kiểm tra lại đạt, ghi sau lần chẩn đoán này.", "At least one item must pass a retest recorded after this diagnosis.");
            return null;
        }

        /// <summary>Đưa bản ghi về Chưa xác minh khi điều kiện kiểm tra lại (R27) không còn đúng.</summary>
        public void HuyXacMinh()
        {
            TrangThaiXacMinh = "Chưa xác minh"; NgayXacMinh = null; MaNguoiDungXacMinh = null;
            MaLoiThucTe = null; TenLoiThucTeLuuTru = null;
            NguonDuLieu = QuanLySuCoMayTinh.Models.ML.TrainingDataSource.UserHistory;
        }

        [ForeignKey("MaPhieu")]
        public virtual PhieuTiepNhan? PhieuTiepNhan { get; set; }

        public virtual ICollection<LichSuChanDoanTrieuChung> TrieuChungs { get; set; } = new List<LichSuChanDoanTrieuChung>();
    }
}
