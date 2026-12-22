using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLySuCoMayTinh.Data;
using QuanLySuCoMayTinh.Models;

namespace QuanLySuCoMayTinh.Controllers
{
    [Authorize]
    public class LinhKienController : Controller
    {
        /// <summary>Số lượng tối đa cho một lần nhập, chặn gõ nhầm.</summary>
        public const int NhapToiDa = 10_000;

        private readonly ApplicationDbContext _context;

        public LinhKienController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: /LinhKien — Danh sách kho linh kiện
        public async Task<IActionResult> Index()
        {
            var danhSach = await _context.LinhKiens
                .OrderBy(lk => lk.LoaiLK)
                .ThenBy(lk => lk.TenLK)
                .ToListAsync();

            return View(danhSach);
        }

        // GET: /LinhKien/Create
        [Authorize(Roles = "Admin KTV,Admin")]
        public IActionResult Create()
        {
            return View(new LinhKien { CoTrangThai = true });
        }

        // POST: /LinhKien/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin KTV,Admin")]
        public async Task<IActionResult> Create(LinhKien model)
        {
            if (!ModelState.IsValid)
                return View(model);

            model.TenLK  = model.TenLK.Trim();
            model.LoaiLK = model.LoaiLK.Trim();

            _context.LinhKiens.Add(model);
            await _context.SaveChangesAsync();

            TempData["SuccessMsg"] = $"Đã thêm linh kiện \"{model.TenLK}\" vào kho.";
            return RedirectToAction(nameof(Index));
        }

        // GET: /LinhKien/Edit/{id}
        [Authorize(Roles = "Admin KTV,Admin")]
        public async Task<IActionResult> Edit(int id)
        {
            var linhKien = await _context.LinhKiens.FindAsync(id);
            if (linhKien is null) return NotFound();
            return View(linhKien);
        }

        // POST: /LinhKien/Edit/{id}
        // tonCu là số tồn lúc mở trang. Tồn kho chỉ bị ghi khi người dùng thật sự sửa và chưa ai thay đổi nó trong lúc đó.
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin KTV,Admin")]
        public async Task<IActionResult> Edit(int id, LinhKien model, int? tonCu)
        {
            if (id != model.MaLK) return BadRequest();
            ViewBag.TonCu = tonCu;
            if (!ModelState.IsValid)  return View(model);

            string ten = model.TenLK.Trim(), loai = model.LoaiLK.Trim();
            bool suaTon = tonCu.HasValue && tonCu != model.SoLuongTon;
            var soDong = await _context.LinhKiens
                .Where(lk => lk.MaLK == id && (!suaTon || lk.SoLuongTon == tonCu))
                .ExecuteUpdateAsync(s => s
                    .SetProperty(lk => lk.TenLK, ten)
                    .SetProperty(lk => lk.LoaiLK, loai)
                    .SetProperty(lk => lk.DonGia, model.DonGia)
                    .SetProperty(lk => lk.CoTrangThai, model.CoTrangThai)
                    .SetProperty(lk => lk.SoLuongTon, lk => suaTon ? model.SoLuongTon : lk.SoLuongTon));

            if (soDong == 0)
            {
                var hienTai = await _context.LinhKiens.AsNoTracking().FirstOrDefaultAsync(lk => lk.MaLK == id);
                if (hienTai is null) return NotFound();
                ModelState.Remove(nameof(LinhKien.SoLuongTon));
                ModelState.AddModelError(nameof(LinhKien.SoLuongTon), Services.UiLanguage.Text(Request,
                    $"Tồn kho vừa đổi từ {tonCu} thành {hienTai.SoLuongTon}. Hãy kiểm tra lại số tồn rồi lưu.",
                    $"Stock has just changed from {tonCu} to {hienTai.SoLuongTon}. Check the quantity and save again."));
                model.SoLuongTon = hienTai.SoLuongTon;
                ViewBag.TonCu = hienTai.SoLuongTon;
                return View(model);
            }

            TempData["SuccessMsg"] = "Đã cập nhật thông tin linh kiện.";
            return RedirectToAction(nameof(Index));
        }

        // POST: /LinhKien/Delete/{id}
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin KTV,Admin")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var linhKien = await _context.LinhKiens
                .Include(lk => lk.SuDungLinhKiens)
                .FirstOrDefaultAsync(lk => lk.MaLK == id);

            if (linhKien is null) return NotFound();

            // Bảo vệ: Không xóa linh kiện đã từng được sử dụng trong phiếu
            if (linhKien.SuDungLinhKiens.Any())
            {
                TempData["ErrorMsg"] = $"Không thể xóa \"{linhKien.TenLK}\" vì đã được sử dụng trong {linhKien.SuDungLinhKiens.Count} phiếu sửa chữa.";
                return RedirectToAction(nameof(Index));
            }

            _context.LinhKiens.Remove(linhKien);
            await _context.SaveChangesAsync();
            TempData["SuccessMsg"] = $"Đã xóa linh kiện \"{linhKien.TenLK}\" khỏi kho.";
            return RedirectToAction(nameof(Index));
        }

        // POST: /LinhKien/NhapKho — Nhập thêm hàng vào kho (tăng SoLuongTon)
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin KTV,Admin")]
        public async Task<IActionResult> NhapKho(int id, int soLuongNhap)
        {
            if (soLuongNhap is < 1 or > NhapToiDa)
            {
                TempData["ErrorMsg"] = Services.UiLanguage.Text(Request,
                    $"Số lượng nhập phải là số nguyên từ 1 đến {NhapToiDa}.", $"Enter a whole number from 1 to {NhapToiDa}.");
                return RedirectToAction(nameof(Index));
            }

            var linhKien = await _context.LinhKiens.AsNoTracking().FirstOrDefaultAsync(lk => lk.MaLK == id);
            if (linhKien is null) return NotFound();

            // Cộng ngay trong một câu lệnh để hai người nhập cùng lúc không ghi đè nhau.
            var soDong = await _context.LinhKiens
                .Where(lk => lk.MaLK == id && lk.SoLuongTon <= int.MaxValue - soLuongNhap)
                .ExecuteUpdateAsync(s => s.SetProperty(lk => lk.SoLuongTon, lk => lk.SoLuongTon + soLuongNhap));
            if (soDong == 0)
            {
                TempData["ErrorMsg"] = Services.UiLanguage.Text(Request, "Không nhập được: tồn kho vượt giới hạn.", "Not added: stock would exceed the limit.");
                return RedirectToAction(nameof(Index));
            }

            var tonMoi = await _context.LinhKiens.Where(lk => lk.MaLK == id).Select(lk => lk.SoLuongTon).FirstOrDefaultAsync();
            TempData["SuccessMsg"] = Services.UiLanguage.Text(Request,
                $"Đã nhập thêm {soLuongNhap} cái \"{linhKien.TenLK}\". Tồn kho hiện tại: {tonMoi}.",
                $"Added {soLuongNhap} units of \"{linhKien.TenLK}\". In stock: {tonMoi}.");
            return RedirectToAction(nameof(Index));
        }
    }
}
