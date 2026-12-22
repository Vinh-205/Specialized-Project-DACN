using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLySuCoMayTinh.Data;
using QuanLySuCoMayTinh.Models;

namespace QuanLySuCoMayTinh.Controllers
{
    [Authorize]
    public class SuDungLinhKienController : Controller
    {
        private readonly ApplicationDbContext _context;

        private readonly ILogger<SuDungLinhKienController> _logger;

        public SuDungLinhKienController(ApplicationDbContext context, ILogger<SuDungLinhKienController> logger)
        {
            _logger = logger;
            _context = context;
        }

        // POST: /SuDungLinhKien/XuatKho
        // ─────────────────────────────────────────────────────────────────────────
        // Luồng nghiệp vụ (toàn bộ trong 1 IDbContextTransaction):
        //  1. Lock record LinhKien để đọc tồn kho mới nhất (tránh race condition).
        //  2. Kiểm tra SoLuongTon >= SoLuongYeuCau.
        //  3. Tạo ChiTietSuaChua mới với TenHangMuc = tên linh kiện và ChiPhi = tổng tiền.
        //  4. Tạo SuDungLinhKien ghi lại DonGiaXuat tại thời điểm xuất.
        //  5. Trừ SoLuongTon trong LinhKien.
        //  6. Commit transaction.
        // ─────────────────────────────────────────────────────────────────────────
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> XuatKho(int maPhieu, int maLK, int soLuong, string? ghiChu, string hinhThuc = "Thay thế", string? chanDoan = null, decimal? donGiaSua = null)
        {
            // Hộp thêm hạng mục nhận lỗi dạng JSON và giữ nguyên dữ liệu đã nhập; biểu mẫu thường về chi tiết phiếu như trước.
            IActionResult TuChoi(string vi, string en)
            {
                var loi = Services.UiLanguage.Text(Request, vi, en);
                if (Request.GuiTuHop()) return BadRequest(new { loi });
                TempData["ErrorMsg"] = loi;
                return RedirectToAction("Details", "PhieuTiepNhan", new { id = maPhieu });
            }

            if (hinhThuc is not ("Thay thế" or "Sửa chữa") || (chanDoan?.Length ?? 0)>1000 || (hinhThuc=="Sửa chữa" && (donGiaSua==null || Request.TienCoDau("donGiaSua") || donGiaSua<0 || donGiaSua!=decimal.Truncate(donGiaSua.Value))))
                return Request.GuiTuHop() ? TuChoi("Nhập đơn giá sửa là số nguyên từ 0 trở lên.", "Enter a repair price as a whole number of 0 or more.") : BadRequest("Hình thức hoặc đơn giá sửa không hợp lệ.");
            // ── Validate đầu vào cơ bản ──────────────────────────────────────────
            if (soLuong <= 0)
                return TuChoi("Số lượng xuất phải ít nhất là 1.", "Issue at least one unit.");
            if (ghiChu?.Trim().Length > 255)
                return TuChoi("Ghi chú tối đa 255 ký tự.", "Notes are limited to 255 characters.");

            // ── Mở Transaction ────────────────────────────────────────────────────
            await using var transaction = await _context.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);

            // Khóa cứng: Chặn xuất kho khi phiếu đã Hoàn thành (Bước 5)
            var phieuCheck = await _context.KhoaPhieuAsync(maPhieu);
            if(phieuCheck==null) return NotFound();
            if(!User.DuocSua(phieuCheck)) return Forbid();
            if (phieuCheck.TrangThai == "Hoàn thành")
                return TuChoi("Phiếu đã thanh toán và khóa cứng. Không thể xuất thêm linh kiện.", "This ticket has been paid and locked. No additional parts can be issued.");

            try
            {
                // STEP 1: Đọc linh kiện và giữ khóa cập nhật để hai phiếu không cùng trừ một tồn kho
                var linhKien = await _context.LinhKiens
                    .FromSql($"SELECT * FROM LINH_KIEN WITH (UPDLOCK, HOLDLOCK) WHERE MaLinhKien = {maLK}")
                    .FirstOrDefaultAsync();

                if (linhKien is null)
                    return TuChoi("Linh kiện không tồn tại trong kho.", "This part was not found in inventory.");

                if (!linhKien.CoTrangThai)
                    return TuChoi($"Linh kiện \"{linhKien.TenLK}\" đã ngừng kinh doanh, không thể xuất kho.", $"Part \"{linhKien.TenLK}\" is discontinued and cannot be issued.");

                // STEP 2: Kiểm tra tồn kho đủ không
                if (hinhThuc == "Thay thế" && linhKien.SoLuongTon < soLuong)
                    return TuChoi($"Tồn kho không đủ! \"{linhKien.TenLK}\" chỉ còn {linhKien.SoLuongTon} cái trong kho.", $"Not enough stock. \"{linhKien.TenLK}\" has {linhKien.SoLuongTon} left.");

                // Chốt giá xuất tại thời điểm này (bất biến, không phụ thuộc giá kho tương lai)
                var donGiaXuat = hinhThuc=="Thay thế" ? linhKien.DonGia : donGiaSua!.Value;
                var tongTien   = donGiaXuat * soLuong;
                var tenHangMuc = soLuong > 1
                    ? $"{linhKien.TenLK} x{soLuong}"
                    : linhKien.TenLK;

                // STEP 3: Tạo ChiTietSuaChua mới
                var chiTiet = new ChiTietSuaChua
                {
                    MaPhieu    = maPhieu,
                    TenHangMuc = tenHangMuc,
                    ChiPhi     = tongTien,
                    GhiChu     = string.IsNullOrWhiteSpace(ghiChu) ? null : ghiChu.Trim()
                };
                _context.ChiTietSuaChuas.Add(chiTiet);

                // SaveChanges lần 1 để EF sinh ra MaCT (identity key) cần cho FK bên dưới
                await _context.SaveChangesAsync();

                // STEP 4: Tạo SuDungLinhKien với Composite Key {MaCT, MaLK}
                var suDung = new SuDungLinhKien
                {
                    MaCT        = chiTiet.MaCT,   // MaCT đã được DB cấp sau SaveChanges
                    MaLK        = maLK,
                    SoLuong     = soLuong,
                    ChanDoan = chanDoan?.Trim(),
                    HinhThuc = hinhThuc,
                    DonGiaXuat  = donGiaXuat       // Chốt giá tại thời điểm xuất
                };
                _context.SuDungLinhKiens.Add(suDung);

                // STEP 5: Trừ lùi số lượng tồn kho
                if (hinhThuc=="Thay thế") linhKien.SoLuongTon -= soLuong;

                // SaveChanges lần 2 — ghi SuDungLinhKien + cập nhật LinhKien
                await _context.SaveChangesAsync();

                // STEP 6: Commit toàn bộ transaction
                await transaction.CommitAsync();

                TempData["SuccessMsg"] = hinhThuc == "Thay thế"
                    ? Services.UiLanguage.Text(Request, $"Đã xuất {soLuong} cái \"{linhKien.TenLK}\" ({tongTien:N0} đ) vào phiếu. Tồn kho còn lại: {linhKien.SoLuongTon}.", $"Issued {soLuong} × \"{linhKien.TenLK}\" ({tongTien:N0} VND) to this ticket. In stock: {linhKien.SoLuongTon}.")
                    : Services.UiLanguage.Text(Request, $"Đã thêm công sửa {soLuong} cái \"{linhKien.TenLK}\" ({tongTien:N0} đ) vào phiếu.", $"Added the repair of {soLuong} × \"{linhKien.TenLK}\" ({tongTien:N0} VND) to this ticket.");
                if (Request.GuiTuHop()) return Json(new { ok = true });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                _logger.LogError(ex, "Xuất kho thất bại, phiếu {MaPhieu}", maPhieu);
                return TuChoi("Không xuất được linh kiện do lỗi hệ thống. Hãy thử lại.", "The part could not be issued because of a system error. Try again.");
            }

            return RedirectToAction("Details", "PhieuTiepNhan", new { id = maPhieu });
        }

        // POST: /SuDungLinhKien/HoanKho — Hoàn trả linh kiện (xóa dòng chi tiết + cộng lại kho)
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin KTV,Admin")]
        public async Task<IActionResult> HoanKho(int maCT, int maLK, int maPhieu)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
            try
            {
                var ticket = await _context.KhoaPhieuAsync(maPhieu);
                var suDung = await _context.SuDungLinhKiens
                    .Include(s => s.ChiTietSuaChua)
                    .Include(s => s.LinhKien)
                    .FirstOrDefaultAsync(s => s.MaCT == maCT && s.MaLK == maLK);

                if (suDung is null)
                {
                    TempData["ErrorMsg"] = QuanLySuCoMayTinh.Services.UiLanguage.Text(Request, "Không tìm thấy bản ghi sử dụng linh kiện.", "The part usage record was not found.");
                    await transaction.RollbackAsync();
                    return RedirectToAction("Details", "PhieuTiepNhan", new { id = maPhieu });
                }

                if(suDung.ChiTietSuaChua?.MaPhieu != maPhieu) return BadRequest();
                if(ticket?.TrangThai=="Hoàn thành") return Conflict("Phiếu đã hoàn thành.");
                if(await _context.SuDungLinhKiens.CountAsync(x=>x.MaCT==maCT)!=1) return Conflict("Phiếu sửa có nhiều chi tiết; không được xóa toàn bộ.");
                // Hoàn trả số lượng về kho
                if (suDung.LinhKien is not null && suDung.HinhThuc == "Thay thế")
                    suDung.LinhKien.SoLuongTon += suDung.SoLuong;

                // Xóa dòng SuDungLinhKien trước (do FK constraint)
                _context.SuDungLinhKiens.Remove(suDung);

                // Xóa luôn dòng ChiTietSuaChua tương ứng
                if (suDung.ChiTietSuaChua is not null)
                    _context.ChiTietSuaChuas.Remove(suDung.ChiTietSuaChua);

                await _context.SaveChangesAsync();

                await _context.HuyXacMinhMatCanCuAsync(maPhieu);
                await transaction.CommitAsync();

                TempData["SuccessMsg"] = QuanLySuCoMayTinh.Services.UiLanguage.Text(Request, "Đã hoàn trả linh kiện về kho thành công.", "The part was returned to inventory.");
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                _logger.LogError(ex, "Hoàn kho thất bại, phiếu {MaPhieu}", maPhieu);
                TempData["ErrorMsg"] = "Không hoàn kho được do lỗi hệ thống. Hãy thử lại.";
            }

            return RedirectToAction("Details", "PhieuTiepNhan", new { id = maPhieu });
        }
    }
}
