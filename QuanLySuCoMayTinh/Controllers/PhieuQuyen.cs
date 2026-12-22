using System.Security.Claims;
using QuanLySuCoMayTinh.Models;

namespace QuanLySuCoMayTinh.Controllers
{
    public static class PhieuQuyen
    {
        /// <summary>Chỉ Admin KTV hoặc KTV phụ trách được thay đổi phiếu.</summary>
        public static bool DuocSua(this ClaimsPrincipal user, PhieuTiepNhan phieu) =>
            user.IsInRole("Admin KTV") || user.FindFirstValue(ClaimTypes.NameIdentifier) == phieu.MaUser_KTV.ToString();
    }
}
