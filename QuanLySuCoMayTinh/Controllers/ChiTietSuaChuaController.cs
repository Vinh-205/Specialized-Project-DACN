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
            if (string.IsNullOrWhiteSpace(TenHangMuc))
            {
                TempData["ErrorMsg"] = "Vui lòng nhập tên dịch vụ sửa chữa.";
                return RedirectToAction("Details", "PhieuTiepNhan", new { id = MaPhieu });
            }

            await using var tx = await _context.Database.BeginTransactionAsync();
            var ticket=await _context.KhoaPhieuAsync(MaPhieu);
            if(ticket==null) return NotFound();
            if(ticket.TrangThai=="Hoàn thành") return Conflict("Phiếu đã hoàn thành.");
            if(!User.IsInRole("Admin KTV") && ticket.MaUser_KTV.ToString()!=User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value) return Forbid();
            if(ChiPhiDV<0 || TenHangMuc.Length>255) return BadRequest();

            var ct = new ChiTietSuaChua
            {
                MaPhieu = MaPhieu,
                TenHangMuc = TenHangMuc.Trim(),
                ChiPhi = ChiPhiDV
            };

            _context.ChiTietSuaChuas.Add(ct);
            await _context.SaveChangesAsync();
            await tx.CommitAsync();

            TempData["Success"] = $"Đã thêm dịch vụ sửa chữa '{ct.TenHangMuc}' thành công!";
            return RedirectToAction("Details", "PhieuTiepNhan", new { id = MaPhieu });
        }
    }
}
