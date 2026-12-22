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

        /// <summary>Số tiền gửi lên có dấu chấm hoặc phẩy: "155.000" sẽ bị đọc thành 155, nên từ chối thay vì ghi sai.</summary>
        public static bool TienCoDau(this HttpRequest request, string ten) =>
            request.HasFormContentType && request.Form[ten].ToString().AsSpan().ContainsAny('.', ',');

        /// <summary>Từ chối yêu cầu bằng trang thông báo chung, giữ nguyên mã HTTP.</summary>
        public static IActionResult TrangLoi(this Controller controller, int ma, string vi, string en)
        {
            controller.Response.StatusCode = ma;
            controller.ViewData["ThongBao"] = Services.UiLanguage.Text(controller.Request, vi, en);
            return controller.View("~/Views/Home/TrangThai.cshtml", ma);
        }
    }
}
