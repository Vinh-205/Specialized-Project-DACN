using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLySuCoMayTinh.Data;
using QuanLySuCoMayTinh.Models;

namespace QuanLySuCoMayTinh.Controllers
{
    [Authorize]
    public class HinhAnhSuCoController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _env;

        // Các định dạng ảnh được phép
        private static readonly HashSet<string> _allowedExtensions = new(StringComparer.OrdinalIgnoreCase)
        { ".jpg", ".jpeg", ".png", ".gif", ".webp" };

        private const long MaxFileSizeBytes = 5 * 1024 * 1024; // 5 MB

        private readonly Services.MaTaiAnh _maTaiAnh;

        public HinhAnhSuCoController(ApplicationDbContext context, IWebHostEnvironment env, Services.MaTaiAnh maTaiAnh)
        {
            _maTaiAnh = maTaiAnh;
            _context = context;
            _env = env;
        }

        /// <summary>Kiểm tra và lưu ảnh cho phiếu; trả về câu báo lỗi, hoặc null khi đã lưu.</summary>
        private async Task<string?> LuuAnhAsync(PhieuTiepNhan phieu, IFormFile? anh, string? moTa)
        {
            if (phieu.TrangThai == "Hoàn thành") return "Phiếu đã hoàn thành, không thể thêm ảnh.";
            if (anh is null || anh.Length == 0) return "Vui lòng chọn file ảnh trước khi tải lên.";
            if (anh.Length > MaxFileSizeBytes) return "Kích thước ảnh vượt quá 5MB. Vui lòng chọn ảnh nhỏ hơn.";
            if (moTa?.Length > 255) return "Mô tả ảnh tối đa 255 ký tự.";
            var ext = Path.GetExtension(anh.FileName).ToLowerInvariant();
            if (!_allowedExtensions.Contains(ext) || !await DungChuKyAnhAsync(anh))
                return "Tệp không phải ảnh hợp lệ. Chỉ chấp nhận JPG, PNG, GIF, WEBP.";

            // wwwroot/uploads/suco/{MaPhieu}/{timestamp}_{ngẫu nhiên}.ext
            var folderRelative = Path.Combine("uploads", "suco", phieu.MaPhieu.ToString());
            var folderAbsolute = Path.Combine(_env.WebRootPath, folderRelative);
            Directory.CreateDirectory(folderAbsolute);
            var safeFileName = $"{DateTimeOffset.UtcNow.ToUnixTimeSeconds()}_{Guid.NewGuid().ToString("N")[..6]}{ext}";
            await using (var stream = new FileStream(Path.Combine(folderAbsolute, safeFileName), FileMode.Create))
                await anh.CopyToAsync(stream);

            _context.HinhAnhSuCos.Add(new HinhAnhSuCo
            {
                MaPhieu = phieu.MaPhieu,
                DuongDanAnh = Path.Combine(folderRelative, safeFileName).Replace('\\', '/'),
                MoTa = moTa,
                NgayChup = DateTime.Now
            });
            await _context.SaveChangesAsync();
            return null;
        }

        /// <summary>Đối chiếu các byte đầu của tệp với chữ ký JPG, PNG, GIF, WEBP thay vì chỉ tin phần đuôi.</summary>
        private static async Task<bool> DungChuKyAnhAsync(IFormFile anh)
        {
            var b = new byte[12];
            await using var s = anh.OpenReadStream();
            var n = await s.ReadAtLeastAsync(b, b.Length, throwOnEndOfStream: false);
            bool Co(int viTri, params byte[] mau) => n >= viTri + mau.Length && b.AsSpan(viTri, mau.Length).SequenceEqual(mau);
            return Co(0, 0xFF, 0xD8, 0xFF)
                || Co(0, 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A)
                || Co(0, 0x47, 0x49, 0x46, 0x38)
                || (Co(0, 0x52, 0x49, 0x46, 0x46) && Co(8, 0x57, 0x45, 0x42, 0x50));
        }

        // POST: /HinhAnhSuCo/Upload
        // Nhận file ảnh, lưu vào wwwroot/uploads/suco/{MaPhieu}/, ghi metadata vào DB.
        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequestSizeLimit(6 * 1024 * 1024)]
        public async Task<IActionResult> Upload(int MaPhieu, IFormFile AnhFile, string? MoTa)
        {
            // ── 1. Validate phiếu tồn tại ──────────────────────────────────────
            var phieu = await _context.PhieuTiepNhans.FindAsync(MaPhieu);
            if (phieu is null)
            {
                TempData["ErrorMsg"] = "Phiếu tiếp nhận không tồn tại.";
                return RedirectToAction("Index", "PhieuTiepNhan");
            }

            if (!User.DuocSua(phieu)) return Forbid();

            var loi = await LuuAnhAsync(phieu, AnhFile, string.IsNullOrWhiteSpace(MoTa) ? null : MoTa.Trim());
            if (loi is null) TempData["SuccessMsg"] = "Tải ảnh lên thành công!";
            else TempData["ErrorMsg"] = loi;
            return RedirectToAction("Details", "PhieuTiepNhan", new { id = MaPhieu });
        }

        // POST: /HinhAnhSuCo/Delete/{id}
        // Xóa ảnh khỏi DB và disk. Trả về JSON cho fetch() từ JS.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var hinhAnh = await _context.HinhAnhSuCos.Include(h => h.PhieuTiepNhan).FirstOrDefaultAsync(h => h.MaHA == id);
            if (hinhAnh is null)
                return NotFound(new { message = "Không tìm thấy hình ảnh." });

            if (!User.DuocSua(hinhAnh.PhieuTiepNhan!)) return Forbid();
            if (hinhAnh.PhieuTiepNhan!.TrangThai == "Hoàn thành")
                return Conflict(new { message = "Phiếu đã hoàn thành, không thể xóa ảnh." });

            var maPhieu = hinhAnh.MaPhieu;

            // Xóa file vật lý trên disk
            var fileAbsolutePath = Path.Combine(_env.WebRootPath, hinhAnh.DuongDanAnh.Replace('/', Path.DirectorySeparatorChar));
            if (System.IO.File.Exists(fileAbsolutePath))
            {
                System.IO.File.Delete(fileAbsolutePath);
            }

            // Xóa record trong database
            _context.HinhAnhSuCos.Remove(hinhAnh);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Đã xóa ảnh thành công.", maPhieu });
        }
        // GET: /HinhAnhSuCo/CountPhotos/{maPhieu}
        // Trả về số lượng ảnh hiện tại — cho polling từ trang Details
        [Route("HinhAnhSuCo/CountPhotos/{maPhieu:int}")]
        public async Task<IActionResult> CountPhotos(int maPhieu)
        {
            var count = await _context.HinhAnhSuCos
                .Where(h => h.MaPhieu == maPhieu)
                .CountAsync();
            return Json(new { count });
        }

        // GET: /HinhAnhSuCo/MobileUpload/{maPhieu}?ma=...
        // Trang tải ảnh cho điện thoại quét QR: không cần đăng nhập nhưng phải có mã ký còn hạn lấy từ chi tiết phiếu.
        [AllowAnonymous]
        [Route("HinhAnhSuCo/MobileUpload/{maPhieu:int}")]
        public async Task<IActionResult> MobileUpload(int maPhieu, string? ma)
        {
            var phieu = _maTaiAnh.HopLe(ma, maPhieu)
                ? await _context.PhieuTiepNhans.Include(p => p.ThietBi).FirstOrDefaultAsync(p => p.MaPhieu == maPhieu)
                : null;
            ViewBag.MaPhieu = maPhieu;
            if (phieu is null || phieu.TrangThai == "Hoàn thành")
            {
                ViewBag.LienKetHetHan = true;
                Response.StatusCode = StatusCodes.Status403Forbidden;
                return View();
            }

            ViewBag.Ma = ma;
            ViewBag.TenThietBi = phieu.ThietBi?.TenTB ?? "Thiết bị";
            return View();
        }

        // POST: /HinhAnhSuCo/MobileUploadPost
        // Điện thoại không có phiên đăng nhập nên mã ký "ma" thay cho cookie và token chống giả mạo.
        [HttpPost]
        [AllowAnonymous]
        [IgnoreAntiforgeryToken]
        [RequestSizeLimit(6 * 1024 * 1024)]
        [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting(Services.BaoMat.CongKhai)]
        public async Task<IActionResult> MobileUploadPost(int MaPhieu, IFormFile AnhFile, string? MoTa, string? ma)
        {
            var phieu = _maTaiAnh.HopLe(ma, MaPhieu) ? await _context.PhieuTiepNhans.FindAsync(MaPhieu) : null;
            var loi = phieu is null
                ? "Liên kết đã hết hạn hoặc không hợp lệ. Hãy mở lại mã QR từ chi tiết phiếu."
                : await LuuAnhAsync(phieu, AnhFile, string.IsNullOrWhiteSpace(MoTa) ? "Ảnh từ thiết bị di động" : MoTa.Trim());
            return Json(new { success = loi is null, message = loi ?? "Tải ảnh lên thành công!" });
        }
    }
}
