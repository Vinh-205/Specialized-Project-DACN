using System.ComponentModel.DataAnnotations.Schema;
namespace QuanLySuCoMayTinh.Models;
[Table("CT_LOI")]
public class ChiTietLoi {
 public int MaPhieu { get; set; }
 public int MaLoi { get; set; }
 public int MaGiaiPhap { get; set; }
 public virtual PhieuTiepNhan PhieuTiepNhan { get; set; } = null!;
 public virtual MaLoi MaLoiNavigation { get; set; } = null!;
 public virtual GiaiPhap GiaiPhap { get; set; } = null!;
}
