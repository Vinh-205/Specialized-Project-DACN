using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace QuanLySuCoMayTinh.Models
{
    [Table("KHACH_HANG")]
    public class KhachHang
    {
        

        [Required, StringLength(100)]
        public string HoTen { get; set; }

        [Key, Required, StringLength(15)]
        public string SDT { get; set; }

        [StringLength(255)]
        public string? DiaChi { get; set; }

        public virtual ICollection<PhieuTiepNhan> PhieuTiepNhans { get; set; } = new List<PhieuTiepNhan>();
    }
}