using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLySuCoMayTinh.Data;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading.Tasks;
using QuanLySuCoMayTinh.Models;

namespace QuanLySuCoMayTinh.Controllers
{
    public class AuthController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AuthController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            // Nếu người dùng đã đăng nhập thì không cho vào lại trang Login mà đá về trang chủ
            if (User.Identity != null && User.Identity.IsAuthenticated)
            {
                return RedirectToAction("Index", "Home");
            }

            ViewData["ReturnUrl"] = returnUrl;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting(Services.BaoMat.DangNhap)]
        public async Task<IActionResult> Login(string username, string password, string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            var jsonResponse = Request.Headers["Accept"].ToString().Contains("application/json");

            // 1. Kiểm tra tài khoản có khớp với Database (Bảng USER)
            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.Username == username);

            var canBamLai = false;
            if (user == null || !Services.MatKhau.KiemTra(user, password, out canBamLai))
            {
                if (jsonResponse) return Unauthorized(new { message = "Tên đăng nhập hoặc mật khẩu không chính xác." });
                ModelState.AddModelError(string.Empty, "Tên đăng nhập hoặc mật khẩu không chính xác.");
                return View();
            }

            if (!user.Status)
            {
                if (jsonResponse) return Unauthorized(new { message = "Tài khoản của bạn đã bị khóa." });
                ModelState.AddModelError(string.Empty, "Tài khoản của bạn đã bị khóa.");
                return View();
            }

            if (canBamLai)
            {
                user.Password_Hash = Services.MatKhau.Bam(user, password);
                await _context.SaveChangesAsync();
            }

            // 2. Lấy thông tin user để lưu vào Cookie (Claims)
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.USERID.ToString()),
                new Claim(ClaimTypes.Name, user.FullName),
                new Claim(ClaimTypes.Role, user.Role ?? "KTV")
            };

            var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var authProperties = new AuthenticationProperties { IsPersistent = true };

            // 3. Tiến hành đăng nhập phiên làm việc
            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(claimsIdentity), authProperties);

            var dashboard = Url.Action("Index", "Home")!;
            var destination = Url.IsLocalUrl(returnUrl) ? returnUrl! : dashboard;
            if (string.Equals(Url.Content(destination).Split('?', '#')[0].TrimEnd('/'), dashboard.TrimEnd('/'), StringComparison.OrdinalIgnoreCase))
                TempData["DashboardEntry"] = true;

            if (jsonResponse) return Json(new { success = true, redirectUrl = Url.Content(destination) });
            return LocalRedirect(destination);
        }

        public async Task<IActionResult> Logout()
        {
            // Xoá Cookie xác thực để thực sự thoát phiên làm việc
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);

            return RedirectToAction("Welcome", "Home");
        }

        [AllowAnonymous]
        [Route("/Account/AccessDenied")]
        public IActionResult AccessDenied() => View();

        // GET: /Auth/Profile
        [Authorize]
        [HttpGet]
        public async Task<IActionResult> Profile()
        {
            var user = await TaiKhoanHienTai();
            return user == null ? NotFound("Không tìm thấy thông tin tài khoản!") : View(user);
        }

        // POST: /Auth/DoiMatKhau — mọi vai trò tự đổi mật khẩu của mình
        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting(Services.BaoMat.DangNhap)]
        public async Task<IActionResult> DoiMatKhau(string? currentPassword, string? newPassword, string? confirmPassword)
        {
            var user = await TaiKhoanHienTai();
            if (user == null) return NotFound("Không tìm thấy thông tin tài khoản!");

            var loi = !Services.MatKhau.KiemTra(user, currentPassword, out _) ? "Mật khẩu hiện tại không chính xác."
                : Services.MatKhau.LoiMatKhau(newPassword, user.Username)
                  ?? (newPassword != confirmPassword ? "Xác nhận mật khẩu không khớp." : null);
            if (loi != null)
            {
                ModelState.AddModelError(string.Empty, loi);
                return View(nameof(Profile), user);
            }

            user.Password_Hash = Services.MatKhau.Bam(user, newPassword!);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Đã đổi mật khẩu thành công!";
            return RedirectToAction(nameof(Profile));
        }

        /// <summary>Tài khoản của phiên đang đăng nhập, lấy theo mã trong cookie.</summary>
        private async Task<User?> TaiKhoanHienTai() =>
            int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? await _context.Users.FindAsync(id) : null;
    }
}
