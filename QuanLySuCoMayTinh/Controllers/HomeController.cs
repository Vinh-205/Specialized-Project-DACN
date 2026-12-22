using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using QuanLySuCoMayTinh.Models;
using Microsoft.EntityFrameworkCore;
using QuanLySuCoMayTinh.Data;

namespace QuanLySuCoMayTinh.Controllers;

public class HomeController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<HomeController> _logger;

    public HomeController(ApplicationDbContext context, ILogger<HomeController> logger)
    {
        _context = context;
        _logger = logger;
    }

    [Authorize]
    [HttpGet]
    public async Task<IActionResult> GetNotificationCounts()
    {
        int countPhieu = await _context.PhieuTiepNhans.CountAsync(p => p.TrangThai == "Chờ khám");
        int countDanhGia = await _context.DanhGiaDichVus.CountAsync();
        return Json(new { tickets = countPhieu, reviews = countDanhGia });
    }

    [Authorize]
    [HttpGet]
    public async Task<IActionResult> GetNotificationsHtml()
    {
        var recentPhieus = await _context.PhieuTiepNhans
            .Include(p => p.ThietBi).Include(p => p.KhachHang)
            .Where(p => p.TrangThai == "Chờ khám")
            .OrderByDescending(p => p.NgayNhan)
            .Take(5).ToListAsync();

        var recentDanhGias = await _context.DanhGiaDichVus
            .Include(d => d.PhieuTiepNhan).ThenInclude(p => p.KhachHang)
            .OrderByDescending(d => d.NgayDG)
            .Take(3).ToListAsync();

        var model = Tuple.Create<IEnumerable<QuanLySuCoMayTinh.Models.PhieuTiepNhan>, IEnumerable<QuanLySuCoMayTinh.Models.DanhGiaDichVu>>(recentPhieus, recentDanhGias);
        return PartialView("_NotificationListPartial", model);
    }

    [Authorize]
    [HttpGet]
    public async Task<IActionResult> GlobalSearch(string q)
    {
        if (string.IsNullOrWhiteSpace(q)) return Json(new object[0]);
        q = q.Trim().ToLower();

        // Tìm trong PhieuTiepNhan: ID phiếu, Tên Thiết Bị, Tên Khách Hàng, Số điện thoại
        var query = _context.PhieuTiepNhans
            .Include(p => p.ThietBi).Include(p => p.KhachHang)
            .Include(p => p.ChiTietLois).ThenInclude(c => c.MaLoiNavigation)
            .AsQueryable();

        bool isNumeric = int.TryParse(q.Replace("hd-", ""), out int maPhieu);

        var results = await query
            .Where(p => 
                (isNumeric && p.MaPhieu == maPhieu) ||
                (p.ThietBi != null && p.ThietBi.TenTB.ToLower().Contains(q)) ||
                (p.ThietBi != null && p.KhachHang != null && (p.KhachHang.HoTen.ToLower().Contains(q) || p.KhachHang.SDT.Contains(q))) ||
                p.ChiTietLois.Any(c=>c.MaLoiNavigation.TenLoi.ToLower().Contains(q))
            )
            .OrderByDescending(p => p.NgayNhan)
            .Take(5)
            .Select(p => new {
                id = p.MaPhieu,
                title = $"HD-{p.MaPhieu:D4} - {p.KhachHang!.HoTen}",
                subtitle = p.ThietBi.TenTB,
                status = p.TrangThai,
                url = Url.Action("Details", "PhieuTiepNhan", new { id = p.MaPhieu })
            })
            .ToListAsync();

        return Json(results);
    }
    // Giữ liên kết cũ của sổ tay cho các dấu trang đã lưu.
    [AllowAnonymous]
    public IActionResult Landing() => RedirectToAction(nameof(Welcome));

    /// <summary>
    /// Trang Welcome — màn hình chào mừng đầu tiên khi mở app.
    /// </summary>
    [AllowAnonymous]
    public IActionResult Welcome()
    {
        return View();
    }

    /// <summary>
    /// Dashboard — yêu cầu đã đăng nhập.
    /// </summary>
    [Authorize]
    public IActionResult Index()
    {
        return View();
    }


    /// <summary>Trang thông báo cho mã lỗi HTTP không có nội dung; mã trạng thái gốc được giữ nguyên.</summary>
    [AllowAnonymous]
    [IgnoreAntiforgeryToken]
    public IActionResult TrangThai(int ma = 404) => View(ma);

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
