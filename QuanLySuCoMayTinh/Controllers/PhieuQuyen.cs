using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using QuanLySuCoMayTinh.Models;

namespace QuanLySuCoMayTinh.Controllers
{
    public static class PhieuQuyen
    {
        /// <summary>Chỉ Admin KTV hoặc KTV phụ trách được thay đổi phiếu.</summary>
        public static bool DuocSua(this ClaimsPrincipal user, PhieuTiepNhan phieu) =>
            user.IsInRole("Admin KTV") || user.FindFirstValue(ClaimTypes.NameIdentifier) == phieu.MaUser_KTV.ToString();

        /// <summary>Biểu mẫu gửi bằng fetch từ hộp thoại: trả lỗi dạng JSON để hiện ngay trong hộp, không chuyển trang.</summary>
        public static bool GuiTuHop(this HttpRequest request) => request.Headers.XRequestedWith == "XMLHttpRequest";

        /// <summary>Từ chối yêu cầu bằng trang thông báo chung, giữ nguyên mã HTTP.</summary>
        public static IActionResult TrangLoi(this Controller controller, int ma, string vi, string en)
        {
            controller.Response.StatusCode = ma;
            controller.ViewData["ThongBao"] = Services.UiLanguage.Text(controller.Request, vi, en);
            return controller.View("~/Views/Home/TrangThai.cshtml", ma);
        }
    }
}
