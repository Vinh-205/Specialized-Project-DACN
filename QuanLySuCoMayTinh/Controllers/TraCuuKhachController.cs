using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using QuanLySuCoMayTinh.Data;

namespace QuanLySuCoMayTinh.Controllers
{
    /// <summary>Tra tên khách cũ khi lập phiếu. Dùng POST để số điện thoại không nằm trên địa chỉ và nhật ký máy chủ.</summary>
    [Authorize]
    public class TraCuuKhachController : Controller
    {
        private readonly ApplicationDbContext _context;

        public TraCuuKhachController(ApplicationDbContext context) => _context = context;

        // POST: /TraCuuKhach/Ten — chỉ trả tên khi số điện thoại khớp hoàn toàn
        [HttpPost]
        [ValidateAntiForgeryToken]
        [EnableRateLimiting(Services.BaoMat.TraCuu)]
        public async Task<IActionResult> Ten(string? soDienThoai)
        {
            // Chuẩn hóa giống PhieuTiepNhanController.Create để tra đúng số sẽ được lưu.
            var sdt = Regex.Replace(soDienThoai ?? "", @"[\s.\-]", "");
            if (!Regex.IsMatch(sdt, @"^(\+84|0)[0-9]{8,10}$")) return Json(new { ten = (string?)null });

            var ten = await _context.KhachHangs.Where(k => k.SDT == sdt).Select(k => k.HoTen).FirstOrDefaultAsync();
            return Json(new { ten });
        }
    }
}
