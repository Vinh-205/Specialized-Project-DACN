using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLySuCoMayTinh.Data;
using QuanLySuCoMayTinh.Models;

namespace QuanLySuCoMayTinh.Controllers
{
    [Authorize]
    public partial class ChiTietSuaChuaController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ChiTietSuaChuaController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ThemDichVu(int MaPhieu, string TenHangMuc, decimal ChiPhiDV)
        {
            // Hộp thêm hạng mục nhận lỗi dạng JSON; biểu mẫu thường giữ cách trả lời cũ.
            IActionResult TuChoi(string vi, string en, Func<IActionResult> cachCu) => Request.GuiTuHop()
                ? BadRequest(new { loi = Services.UiLanguage.Text(Request, vi, en) }) : cachCu();

            if (string.IsNullOrWhiteSpace(TenHangMuc))
                return TuChoi("Vui lòng nhập tên dịch vụ sửa chữa.", "Enter a service name.", () =>
                {
                    TempData["ErrorMsg"] = Services.UiLanguage.Text(Request, "Vui lòng nhập tên dịch vụ sửa chữa.", "Enter a service name.");
                    return RedirectToAction("Details", "PhieuTiepNhan", new { id = MaPhieu });
                });

            await using var tx = await _context.Database.BeginTransactionAsync();
            var ticket=await _context.KhoaPhieuAsync(MaPhieu);
            if(ticket==null) return NotFound();
            if(ticket.TrangThai=="Hoàn thành") return Request.GuiTuHop() ? Conflict(new { loi = Services.UiLanguage.Text(Request, "Phiếu đã hoàn thành.", "This ticket is complete.") }) : Conflict("Phiếu đã hoàn thành.");
            if(!User.DuocSua(ticket)) return Forbid();
            if(!ModelState.IsValid || Request.TienCoDau("ChiPhiDV") || ChiPhiDV<0 || ChiPhiDV!=decimal.Truncate(ChiPhiDV) || TenHangMuc.Length>255)
                return TuChoi("Tên dịch vụ tối đa 255 ký tự, phí là số nguyên từ 0 trở lên.", "Use up to 255 characters for the name and a whole number of 0 or more for the fee.", BadRequest);

            var ct = new ChiTietSuaChua
            {
                MaPhieu = MaPhieu,
                TenHangMuc = TenHangMuc.Trim(),
                ChiPhi = ChiPhiDV
            };

            _context.ChiTietSuaChuas.Add(ct);
            await _context.SaveChangesAsync();
            await tx.CommitAsync();

            TempData["Success"] = Services.UiLanguage.Text(Request, $"Đã thêm dịch vụ '{ct.TenHangMuc}'.", $"Service '{ct.TenHangMuc}' added.");
            if (Request.GuiTuHop()) return Json(new { ok = true });
            return RedirectToAction("Details", "PhieuTiepNhan", new { id = MaPhieu });
        }

        /// <summary>Xóa dòng dịch vụ nhập nhầm. Dòng có linh kiện phải hoàn kho, không xóa ở đây.</summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> XoaDichVu(int maCT)
        {
            await using var tx = await _context.Database.BeginTransactionAsync();
            var maPhieu = await _context.ChiTietSuaChuas.Where(x => x.MaCT == maCT).Select(x => (int?)x.MaPhieu).FirstOrDefaultAsync();
            var phieu = maPhieu == null ? null : await _context.KhoaPhieuAsync(maPhieu.Value);
            if (phieu == null) return NotFound();
            if (!User.DuocSua(phieu)) return Forbid();
            if (phieu.TrangThai == "Hoàn thành")
                return this.TrangLoi(409, "Phiếu đã hoàn thành, không thể xóa dịch vụ.", "This ticket is complete. Services can no longer be deleted.");
            // Đọc lại sau khi đã khóa phiếu: yêu cầu gửi cùng lúc có thể vừa xóa dòng này.
            var ct = await _context.ChiTietSuaChuas.Include(x => x.SuDungLinhKiens).FirstOrDefaultAsync(x => x.MaCT == maCT);
            if (ct == null) return NotFound();
            if (ct.SuDungLinhKiens.Count > 0)
                return this.TrangLoi(409, "Dòng này có linh kiện. Hãy dùng nút hoàn trả linh kiện về kho.", "This item includes a part. Return the part to inventory instead.");

            _context.ChiTietSuaChuas.Remove(ct);
            await _context.SaveChangesAsync();
            await _context.HuyXacMinhMatCanCuAsync(phieu.MaPhieu);
            var tong = await _context.ChiTietSuaChuas.Where(x => x.MaPhieu == phieu.MaPhieu).SumAsync(x => x.ChiPhi);
            await tx.CommitAsync();

            TempData["Success"] = Services.UiLanguage.Text(Request, $"Đã xóa dịch vụ '{ct.TenHangMuc}'. Tổng chi phí còn {tong:N0} đ.", $"Service '{ct.TenHangMuc}' deleted. The total is now {tong:N0} VND.");
            return RedirectToAction("Details", "PhieuTiepNhan", new { id = phieu.MaPhieu });
        }
    }
}
