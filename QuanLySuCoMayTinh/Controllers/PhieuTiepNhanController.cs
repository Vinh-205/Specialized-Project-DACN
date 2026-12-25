using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLySuCoMayTinh.Data;
using QuanLySuCoMayTinh.Models;
using System.Security.Claims;
using System;

namespace QuanLySuCoMayTinh.Controllers
{
    [Authorize]
    public class PhieuTiepNhanController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly Services.SongNguClassifier _songNgu;

        private readonly Services.KetQuaSuaClassifier _ketQuaSua;
        private readonly Services.MaTaiAnh _maTaiAnh;

        public PhieuTiepNhanController(ApplicationDbContext context, Services.SongNguClassifier songNgu, Services.KetQuaSuaClassifier ketQuaSua, Services.MaTaiAnh maTaiAnh)
        {
            _maTaiAnh = maTaiAnh;
            _ketQuaSua = ketQuaSua;
            _context = context;
            _songNgu = songNgu;
        }

        private Services.YeuCauGoiY GoiYYeuCauKetHop(string? moTa) =>
            Services.SongNguClassifier.KetHop(Services.YeuCauSuggester.Suggest(moTa), _songNgu.Predict(moTa));

        // GET: Danh sách phiếu tiếp nhận
        public async Task<IActionResult> Index(string searchString, string trangThai)
        {
            var query = _context.PhieuTiepNhans
                .Include(p => p.ThietBi).Include(p => p.KhachHang)
                .Include(p => p.User_KTV)
                .LocDanhSach(searchString, trangThai);

            ViewData["CurrentSearch"] = searchString;
            ViewData["CurrentFilter"] = string.IsNullOrEmpty(trangThai) ? "Tất cả trạng thái" : trangThai;

            var danhSachPhieu = await query.ToListAsync();
            return View(danhSachPhieu);
        }

        // GET: Hiển thị form lập phiếu
        public IActionResult Create()
        {
            return View();
        }

        // GET: gợi ý phân loại/ưu tiên từ mô tả sự cố (luật từ khóa, chỉ để KTV tham khảo)
        [HttpGet]
        [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting(Services.BaoMat.GoiAI)]
        public IActionResult GoiYYeuCau(string? moTa)
        {
            if ((moTa?.Length ?? 0) > 4000) return BadRequest();
            var g = GoiYYeuCauKetHop(moTa);
            return Json(new { phanLoai = g.PhanLoai, mucDo = g.MucDoUuTien, lyDo = g.LyDo, nguon = g.Nguon });
        }

        // POST: Nhận dữ liệu từ form và lưu vào database
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(string tenKhachHang, string soDienThoai, string tenThietBi, string? cauHinh, string? ngoaiQuan, string submitAction, string? moTaSuCo = null, string? phanLoaiYeuCau = null, string? mucDoUuTien = null)
        {
            if (string.IsNullOrWhiteSpace(tenKhachHang) || string.IsNullOrWhiteSpace(soDienThoai) || string.IsNullOrWhiteSpace(tenThietBi))
            {
                ModelState.AddModelError(string.Empty, QuanLySuCoMayTinh.Services.UiLanguage.Text(Request, "Vui lòng nhập đầy đủ thông tin Khách hàng và Thiết bị.", "Enter all required customer and device details."));
                return View();
            }

            if ((moTaSuCo?.Length ?? 0) > 4000 || (phanLoaiYeuCau?.Length ?? 0) > 100 || (mucDoUuTien?.Length ?? 0) > 30) {
                ModelState.AddModelError(string.Empty, QuanLySuCoMayTinh.Services.UiLanguage.Text(Request, "Thông tin sự cố vượt giới hạn cho phép.", "The issue details exceed the allowed length.")); return View();
            }

            tenKhachHang = tenKhachHang.Trim();
            tenThietBi = tenThietBi.Trim();
            if (tenKhachHang.Length > 100 || tenThietBi.Length > 100 || (cauHinh?.Trim().Length ?? 0) > 255 || (ngoaiQuan?.Trim().Length ?? 0) > 500)
            {
                ModelState.AddModelError(string.Empty, QuanLySuCoMayTinh.Services.UiLanguage.Text(Request, "Họ tên và thiết bị tối đa 100 ký tự, cấu hình 255 ký tự, ngoại quan 500 ký tự.", "Names are limited to 100 characters, configuration to 255 and appearance to 500."));
                return View();
            }

            soDienThoai = System.Text.RegularExpressions.Regex.Replace(soDienThoai, @"[\s.\-]", "");
            if (!System.Text.RegularExpressions.Regex.IsMatch(soDienThoai, @"^(\+84|0)[0-9]{8,10}$"))
            {
                ModelState.AddModelError(string.Empty, QuanLySuCoMayTinh.Services.UiLanguage.Text(Request, "Số điện thoại không hợp lệ. Nhập số bắt đầu bằng 0 hoặc +84.", "Enter a valid phone number starting with 0 or +84."));
                return View();
            }
            await using var intakeTransaction = await _context.Database.BeginTransactionAsync();
            // 1. Tìm hoặc tạo mới Khách Hàng theo Số điện thoại
            var khachHang = await _context.KhachHangs.FirstOrDefaultAsync(k => k.SDT == soDienThoai);
            if (khachHang == null)
            {
                khachHang = new KhachHang { HoTen = tenKhachHang, SDT = soDienThoai };
                _context.KhachHangs.Add(khachHang);
                await _context.SaveChangesAsync();
            }

            // 2. Tạo mới Thiết Bị cho Khách hàng này (bao gồm cấu hình + ngoại quan)
            var thietBi = new ThietBi
            {
                TenTB = tenThietBi,

                CauHinh = string.IsNullOrWhiteSpace(cauHinh) ? null : cauHinh.Trim(),
                NgoaiQuan = string.IsNullOrWhiteSpace(ngoaiQuan) ? null : ngoaiQuan.Trim()
            };
            _context.ThietBis.Add(thietBi);
            await _context.SaveChangesAsync();

            // Gợi ý (luật từ khóa): chỉ lưu vào MucDoUuTienDeXuat; phân loại chỉ điền khi KTV để trống. Không ghi đè lựa chọn của KTV.
            var goiY = string.IsNullOrWhiteSpace(moTaSuCo) ? null : GoiYYeuCauKetHop(moTaSuCo);
            if (string.IsNullOrWhiteSpace(phanLoaiYeuCau) && goiY != null && goiY.PhanLoai != "Chưa rõ") phanLoaiYeuCau = goiY.PhanLoai;

            // 3. Lập Phiếu tiếp nhận - trạng thái "Chờ khám" (Bước 1)
            var phieu = new PhieuTiepNhan
            {
                MaTB = thietBi.MaTB,
                SoDienThoai = khachHang.SDT,
                NgayNhan = DateTime.Now,
                TrangThai = "Chờ khám",
                MoTaSuCo = moTaSuCo,
                PhanLoaiYeuCau = phanLoaiYeuCau,
                MucDoUuTien = mucDoUuTien,
                MucDoUuTienDeXuat = goiY?.MucDoUuTien,
                MaUser_KTV = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier))
            };

            _context.Add(phieu);
            await _context.SaveChangesAsync();

            await intakeTransaction.CommitAsync();
            TempData["Success"] = QuanLySuCoMayTinh.Services.UiLanguage.Text(Request, $"Đã lập phiếu tiếp nhận #HD-{phieu.MaPhieu:D4} thành công!", $"Intake ticket #HD-{phieu.MaPhieu:D4} created.");
            TempData["PlayTicketSound"] = true;

            if (submitAction == "diagnose")
            {
                return RedirectToAction("Index", "TroLyChanDoan", new { maPhieu = phieu.MaPhieu });
            }

            return RedirectToAction("Details", new { id = phieu.MaPhieu });
        }

        // GET: Xem chi tiết phiếu tiếp nhận
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var phieu = await _context.PhieuTiepNhans
                .Include(p => p.ThietBi).Include(p => p.KhachHang)
                .Include(p => p.User_KTV)
                .Include(p => p.ChiTietLois).ThenInclude(c => c.MaLoiNavigation)
                .Include(p => p.ChiTietLois).ThenInclude(c => c.GiaiPhap)
                .Include(p => p.ChiTietSuaChuas)
                    .ThenInclude(ct => ct.SuDungLinhKiens)
                        .ThenInclude(s => s.LinhKien)
                .Include(p => p.HinhAnhSuCos)        // ← Ảnh chứng cứ sự cố
                .Include(p => p.DanhGiaDichVu)
                .FirstOrDefaultAsync(p => p.MaPhieu == id);

            if (phieu == null) return NotFound();

            ViewBag.DuocSua = User.DuocSua(phieu);
            ViewBag.MaTaiAnh = User.DuocSua(phieu) && phieu.TrangThai != "Hoàn thành" ? _maTaiAnh.Tao(phieu.MaPhieu) : null;
            ViewBag.KhaNangSua = _ketQuaSua.DuDoan(phieu.MoTaSuCo);   // gợi ý học máy, không lưu vào database
            ViewBag.LichSuChanDoan = await _context.LichSuChanDoans.Where(x => x.MaPhieu == id).OrderByDescending(x => x.ThoiGian).ToListAsync();
            ViewBag.KhoLinhKien = await _context.LinhKiens
                .Where(lk => lk.CoTrangThai && lk.SoLuongTon > 0)
                .OrderBy(lk => lk.TenLK)
                .ToListAsync();

            // ── Gợi ý linh kiện dựa trên chẩn đoán AI ──
            // Mapping MaLoiID → danh sách LoaiLK phù hợp
            var loiToLoai = new Dictionary<int, string[]>
            {
                // Phần cứng - GPU/Màn hình
                { 1, new[] { "Card đồ họa", "Cáp tín hiệu" } },
                { 2, new[] { "Cáp tín hiệu" } },
                { 4, new[] { "Màn hình laptop", "Màn hình", "Cáp tín hiệu" } },
                { 5, new[] { "Cáp tín hiệu", "Màn hình laptop" } },
                // Nguồn & Pin
                { 6, new[] { "Nguồn" } },
                { 7, new[] { "Pin laptop" } },
                { 8, new[] { "Linh kiện mainboard", "Pin laptop" } },
                { 9, new[] { "Cổng kết nối", "Sạc laptop" } },
                // Tản nhiệt
                { 10, new[] { "Tản nhiệt", "Vật tư" } },
                { 11, new[] { "Vật tư", "Tản nhiệt" } },
                // RAM & Ổ cứng
                { 12, new[] { "RAM" } },
                { 13, new[] { "Ổ cứng" } },
                { 14, new[] { "Ổ cứng" } },
                // Hệ điều hành
                { 15, new[] { "Ổ cứng", "Phần mềm & Công cụ" } },
                { 16, new[] { "Phần mềm & Công cụ", "Ổ cứng" } },
                { 17, new[] { "Phần mềm & Công cụ" } },
                { 18, new[] { "Phần mềm & Công cụ" } },
                { 19, new[] { "Phần mềm & Công cụ" } },
                // Phần mềm & Bảo mật
                { 20, new[] { "Phần mềm & Công cụ" } },
                { 21, new[] { "Phần mềm & Công cụ" } },
                { 22, new[] { "Phần mềm & Công cụ" } },
                // BSOD
                { 23, new[] { "RAM", "Ổ cứng", "Phần mềm & Công cụ" } },
                { 24, new[] { "Phần mềm & Công cụ", "Card mạng" } },
                { 25, new[] { "Phần mềm & Công cụ", "Ổ cứng" } },
                { 26, new[] { "RAM" } },
                { 27, new[] { "RAM", "Ổ cứng" } },
                // Mạng
                { 28, new[] { "Card mạng" } },
                { 29, new[] { "Card mạng" } },
                { 30, new[] { "Phần mềm & Công cụ", "Card mạng" } },
                { 31, new[] { "Phần mềm & Công cụ", "Card mạng" } },
                { 32, new[] { "Card mạng" } },
                // Bàn phím & Touchpad
                { 33, new[] { "Bàn phím" } },
                { 34, new[] { "Touchpad", "Phần mềm & Công cụ" } },
                // Âm thanh & USB
                { 35, new[] { "Card âm thanh", "Phần mềm & Công cụ" } },
                { 36, new[] { "Card mở rộng", "Cổng kết nối" } },
            };

            List<int> goiYIds = new();
            if (phieu.MaLoi_CD.HasValue && loiToLoai.TryGetValue(phieu.MaLoi_CD.Value, out var loais))
            {
                var allParts = (List<LinhKien>)ViewBag.KhoLinhKien;
                goiYIds = allParts
                    .Where(lk => loais.Contains(lk.LoaiLK))
                    .Select(lk => lk.MaLK)
                    .ToList();
            }
            ViewBag.GoiYLinhKienIds = goiYIds;

            ViewBag.LocalIp = IpNoiBo();

            return View(phieu);
        }

        /// <summary>IP nội bộ để điện thoại cùng mạng quét QR khi trang đang mở ở localhost; null khi web chạy bằng tên miền.</summary>
        private string? IpNoiBo()
        {
            if (Request.Host.Host is not ("localhost" or "127.0.0.1" or "[::1]")) return null;
            try
            {
                // Lấy card mạng có cổng ra Internet (Wi-Fi, dây), bỏ qua card ảo của Docker, WSL vì điện thoại không tới được.
                return System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces()
                    .Where(n => n.OperationalStatus == System.Net.NetworkInformation.OperationalStatus.Up)
                    .Select(n => n.GetIPProperties())
                    .Where(n => n.GatewayAddresses.Any(g => g.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork && !g.Address.Equals(System.Net.IPAddress.Any)))
                    .SelectMany(n => n.UnicastAddresses)
                    .Select(a => a.Address)
                    .FirstOrDefault(ip => ip.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork && !System.Net.IPAddress.IsLoopback(ip))?.ToString();
            }
            catch (System.Net.NetworkInformation.NetworkInformationException) { return null; }
        }

        // POST: PhieuTiepNhan/UpdateGhiChuNoiBo
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin KTV,Admin,KTV")]
        public async Task<IActionResult> UpdateGhiChuNoiBo(int id, string ghiChu)
        {
            var phieu = await _context.PhieuTiepNhans.FindAsync(id);
            if (phieu == null) return NotFound();
            if (!User.DuocSua(phieu)) return Forbid();

            phieu.GhiChuNoiBo = ghiChu;
            _context.Update(phieu);
            await _context.SaveChangesAsync();

            TempData["Success"] = QuanLySuCoMayTinh.Services.UiLanguage.Text(Request, "Đã cập nhật ghi chú nội bộ thành công.", "Internal notes saved.");
            return RedirectToAction(nameof(Details), new { id = phieu.MaPhieu });
        }

        public async Task<IActionResult> Print(int? id, string type = "all")
        {
            if (id == null) return NotFound();

            var phieu = await _context.PhieuTiepNhans
                .Include(p => p.ThietBi).Include(p => p.KhachHang)
                .Include(p => p.User_KTV)
                .Include(p => p.ChiTietLois).ThenInclude(c => c.MaLoiNavigation)
                .Include(p => p.ChiTietLois).ThenInclude(c => c.GiaiPhap)
                .Include(p => p.ChiTietSuaChuas)
                    .ThenInclude(ct => ct.SuDungLinhKiens)
                        .ThenInclude(s => s.LinhKien)
                .Include(p => p.HinhAnhSuCos)
                .Include(p => p.DanhGiaDichVu)
                .FirstOrDefaultAsync(p => p.MaPhieu == id);

            if (phieu == null) return NotFound();

            ViewBag.LocalIp = IpNoiBo();

            ViewBag.PrintType = type;
            return View(phieu);
        }

        // GET: Hiển thị form chỉnh sửa phiếu (chặn nếu đã Hoàn thành)
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var phieu = await NapFormSua(id.Value);
            if (phieu == null) return NotFound();
            if (!User.DuocSua(phieu)) return Forbid();

            // Khóa cứng: Không cho sửa phiếu đã Hoàn thành (Bước 5 - Bảo toàn kế toán)
            if (phieu.TrangThai == "Hoàn thành")
            {
                TempData["ErrorMsg"] = QuanLySuCoMayTinh.Services.UiLanguage.Text(Request, "Đơn này đã được thanh toán và khóa cứng. Không được phép chỉnh sửa.", "This ticket has been paid and locked. It cannot be edited.");
                return RedirectToAction("Details", new { id });
            }

            return View(phieu);
        }

        /// <summary>Nạp phiếu cho trang sửa kèm số phiếu dùng chung hồ sơ khách.</summary>
        private async Task<PhieuTiepNhan?> NapFormSua(int id)
        {
            var phieu = await _context.PhieuTiepNhans.AsNoTracking()
                .Include(p => p.User_KTV).Include(p => p.KhachHang).Include(p => p.ThietBi)
                .FirstOrDefaultAsync(p => p.MaPhieu == id);
            if (phieu != null) ViewBag.SoPhieuCuaKhach = await _context.PhieuTiepNhans.CountAsync(p => p.SoDienThoai == phieu.SoDienThoai);
            return phieu;
        }

        /// <summary>Sửa thông tin tiếp nhận. Số điện thoại là khóa của khách nên không đổi ở đây.</summary>
        private async Task<IActionResult> SuaThongTin(int id, string? tenKhachHang, string? tenThietBi, string? moTaSuCo, string? phanLoaiYeuCau, string? mucDoUuTien)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync();
            var phieu = await _context.KhoaPhieuAsync(id);
            if (phieu == null) return NotFound();
            if (!User.DuocSua(phieu)) return Forbid();
            if (phieu.TrangThai == "Hoàn thành")
            {
                TempData["ErrorMsg"] = QuanLySuCoMayTinh.Services.UiLanguage.Text(Request, "Phiếu đã hoàn thành, không thể chỉnh sửa.", "Completed tickets cannot be edited.");
                return RedirectToAction("Details", new { id });
            }

            static string? Gon(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
            (tenKhachHang, tenThietBi, moTaSuCo, phanLoaiYeuCau, mucDoUuTien) = (Gon(tenKhachHang), Gon(tenThietBi), Gon(moTaSuCo), Gon(phanLoaiYeuCau), Gon(mucDoUuTien));
            var loi = tenKhachHang == null || tenThietBi == null ? QuanLySuCoMayTinh.Services.UiLanguage.Text(Request, "Vui lòng nhập tên khách hàng và tên máy.", "Enter the customer name and device name.")
                : tenKhachHang.Length > 100 || tenThietBi.Length > 100 ? QuanLySuCoMayTinh.Services.UiLanguage.Text(Request, "Tên khách hàng và tên máy tối đa 100 ký tự.", "Customer and device names are limited to 100 characters.")
                : moTaSuCo?.Length > 4000 || phanLoaiYeuCau?.Length > 100 || mucDoUuTien?.Length > 30 ? QuanLySuCoMayTinh.Services.UiLanguage.Text(Request, "Thông tin sự cố vượt giới hạn cho phép.", "The issue details exceed the allowed length.")
                : null;
            if (loi != null)
            {
                await transaction.RollbackAsync();
                ModelState.Clear();
                ModelState.AddModelError(string.Empty, loi);
                Response.StatusCode = StatusCodes.Status400BadRequest;
                return View("Edit", await NapFormSua(id));
            }

            (await _context.KhachHangs.FirstAsync(k => k.SDT == phieu.SoDienThoai)).HoTen = tenKhachHang!;

            var thietBi = await _context.ThietBis.FirstAsync(t => t.MaTB == phieu.MaTB);
            if (thietBi.TenTB != tenThietBi)
            {
                // Dữ liệu cũ có thể gắn chung một máy cho hai khách: tách máy riêng để không đổi tên trên phiếu của khách kia.
                if (await _context.PhieuTiepNhans.AnyAsync(p => p.MaTB == phieu.MaTB && p.SoDienThoai != phieu.SoDienThoai))
                    phieu.ThietBi = new ThietBi { TenTB = tenThietBi!, CauHinh = thietBi.CauHinh, NgoaiQuan = thietBi.NgoaiQuan };
                else thietBi.TenTB = tenThietBi!;
            }

            if (phieu.MoTaSuCo?.ReplaceLineEndings() != moTaSuCo?.ReplaceLineEndings())
            {
                phieu.MoTaSuCo = moTaSuCo;
                phieu.MucDoUuTienDeXuat = moTaSuCo == null ? null : GoiYYeuCauKetHop(moTaSuCo).MucDoUuTien;
            }
            phieu.PhanLoaiYeuCau = phanLoaiYeuCau;
            phieu.MucDoUuTien = mucDoUuTien;
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
            TempData["Success"] = QuanLySuCoMayTinh.Services.UiLanguage.Text(Request, $"Đã lưu thông tin phiếu #HD-{id:D4}.", $"Ticket #HD-{id:D4} saved.");
            return RedirectToAction(nameof(Details), new { id });
        }

        /// <summary>Đưa phiếu đang sửa chữa về bước kiểm tra; lỗi, linh kiện và chi phí đã ghi được giữ nguyên.</summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DuaVeKiemTra(int id)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync();
            var phieu = await _context.KhoaPhieuAsync(id);
            if (phieu == null) return NotFound();
            if (!User.DuocSua(phieu)) return Forbid();
            if (phieu.TrangThai != "Đang sửa chữa")
                TempData["ErrorMsg"] = QuanLySuCoMayTinh.Services.UiLanguage.Text(Request, "Chỉ đưa về kiểm tra được khi phiếu đang sửa chữa.", "Only a ticket in repair can return to inspection.");
            else
            {
                phieu.TrangThai = "Đang kiểm tra";
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();
                TempData["Success"] = QuanLySuCoMayTinh.Services.UiLanguage.Text(Request, $"Đã đưa phiếu #HD-{id:D4} về bước kiểm tra.", $"Ticket #HD-{id:D4} returned to inspection.");
            }
            return RedirectToAction(nameof(Details), new { id });
        }

        // POST: Cập nhật phiếu. Biểu mẫu hiện nay gửi tenKhachHang...; lời gọi kiểu cũ (thiết bị, ngày nhận, trạng thái, người phụ trách) vẫn được nhận.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("MaPhieu,MaTB,NgayNhan,TrangThai,MaUser_KTV")] PhieuTiepNhan phieu,
            string? tenKhachHang = null, string? tenThietBi = null, string? moTaSuCo = null, string? phanLoaiYeuCau = null, string? mucDoUuTien = null)
        {
            if (Request.Form.ContainsKey(nameof(tenKhachHang)))
                return await SuaThongTin(id, tenKhachHang, tenThietBi, moTaSuCo, phanLoaiYeuCau, mucDoUuTien);
            if (id != phieu.MaPhieu) return NotFound();

            // Bỏ qua kiểm tra các property liên kết (navigation properties)
            ModelState.Remove("SoDienThoai");
            ModelState.Remove("ThietBi");
            ModelState.Remove("User_KTV");
            ModelState.Remove("MaLoiNavigation");
            ModelState.Remove("ChiTietSuaChuas");

            if (ModelState.IsValid)
            {
                await using var transaction = await _context.Database.BeginTransactionAsync();
                var existingPhieu = await _context.KhoaPhieuAsync(id);
                if (existingPhieu == null) return NotFound();
                if (!User.DuocSua(existingPhieu)) return Forbid();

                // 1. Không cho sửa phiếu đã Hoàn thành
                if (existingPhieu.TrangThai == "Hoàn thành")
                {
                    TempData["ErrorMsg"] = QuanLySuCoMayTinh.Services.UiLanguage.Text(Request, "Phiếu đã hoàn thành, không thể chỉnh sửa.", "Completed tickets cannot be edited.");
                    return RedirectToAction("Details", new { id });
                }

                // 2. Không được chọn Hoàn thành thủ công (phải qua form Chốt Phí)
                if (phieu.TrangThai == "Hoàn thành")
                {
                    ModelState.AddModelError("TrangThai", QuanLySuCoMayTinh.Services.UiLanguage.Text(Request, "Vui lòng sử dụng nút [Chốt Phí] trong chi tiết phiếu để Hoàn thành.", "Use Finalize charges on the ticket details page to complete the ticket."));
                }
                else if (phieu.TrangThai is not ("Chờ khám" or "Đang kiểm tra" or "Đang sửa chữa"))
                {
                    ModelState.AddModelError("TrangThai", QuanLySuCoMayTinh.Services.UiLanguage.Text(Request, "Trạng thái không hợp lệ.", "Invalid status."));
                }
                // 3. Logic: Chờ khám không nhảy cóc sang Đang sửa chữa
                else if (existingPhieu.TrangThai == "Chờ khám" && phieu.TrangThai == "Đang sửa chữa")
                {
                    ModelState.AddModelError("TrangThai", QuanLySuCoMayTinh.Services.UiLanguage.Text(Request, "Phải qua bước 'Đang kiểm tra' trước khi 'Đang sửa chữa'.", "Move the ticket to Under inspection before moving it to In repair."));
                }
                // 4. Logic: Không lùi từ Đang sửa chữa về Chờ khám
                else if (existingPhieu.TrangThai == "Đang sửa chữa" && phieu.TrangThai == "Chờ khám")
                {
                    ModelState.AddModelError("TrangThai", QuanLySuCoMayTinh.Services.UiLanguage.Text(Request, "Không thể lùi từ 'Đang sửa chữa' về 'Chờ khám'.", "A ticket in repair cannot return to Awaiting diagnosis."));
                }

                if (existingPhieu.NgayTra_DK < phieu.NgayNhan)
                    ModelState.AddModelError("NgayNhan", QuanLySuCoMayTinh.Services.UiLanguage.Text(Request, "Ngày nhận không được sau ngày trả dự kiến.", "The intake date cannot be after the expected return date."));
                if (!await _context.ThietBis.AnyAsync(t => t.MaTB == phieu.MaTB))
                    ModelState.AddModelError("MaTB", QuanLySuCoMayTinh.Services.UiLanguage.Text(Request, "Thiết bị không tồn tại.", "The device was not found."));
                // Chỉ Admin KTV được chuyển người phụ trách, và chỉ chuyển cho tài khoản đang hoạt động.
                if (phieu.MaUser_KTV != existingPhieu.MaUser_KTV &&
                    (!User.IsInRole("Admin KTV") || !await _context.Users.AnyAsync(u => u.USERID == phieu.MaUser_KTV && u.Status)))
                    ModelState.AddModelError("MaUser_KTV", QuanLySuCoMayTinh.Services.UiLanguage.Text(Request, "Không thể chuyển phiếu cho người phụ trách này.", "The ticket cannot be reassigned to this technician."));

                if (ModelState.IsValid)
                {
                    existingPhieu.MaTB = phieu.MaTB;
                    existingPhieu.NgayNhan = phieu.NgayNhan;
                    existingPhieu.MaUser_KTV = phieu.MaUser_KTV;
                    existingPhieu.TrangThai = phieu.TrangThai;

                    await _context.SaveChangesAsync();
                    await transaction.CommitAsync();
                    TempData["Success"] = QuanLySuCoMayTinh.Services.UiLanguage.Text(Request, $"Đã cập nhật thông tin phiếu #HD-{phieu.MaPhieu:D4} thành công!", $"Ticket #HD-{phieu.MaPhieu:D4} updated.");
                    return RedirectToAction(nameof(Index));
                }
            }

            var hienTai = await NapFormSua(id);
            return hienTai == null ? NotFound() : View(hienTai);
        }

        // POST: Xoá phiếu tiếp nhận (chặn nếu đã Hoàn thành hoặc còn linh kiện đã xuất)
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync();
            var phieu = await _context.KhoaPhieuAsync(id);
            if (phieu != null)
            {
                if (!User.DuocSua(phieu)) return Forbid();
                // Khóa cứng: Không cho xóa phiếu đã Hoàn thành
                if (phieu.TrangThai == "Hoàn thành")
                {
                    TempData["ErrorMsg"] = QuanLySuCoMayTinh.Services.UiLanguage.Text(Request, "Không thể xóa phiếu đã thanh toán và khóa cứng.", "Paid and locked tickets cannot be deleted.");
                    return RedirectToAction("Details", new { id });
                }
                if (await _context.SuDungLinhKiens.AnyAsync(s => s.ChiTietSuaChua!.MaPhieu == id && s.HinhThuc == "Thay thế"))
                {
                    TempData["ErrorMsg"] = QuanLySuCoMayTinh.Services.UiLanguage.Text(Request, "Phiếu đã xuất linh kiện. Hãy hoàn kho trước khi xóa phiếu.", "Parts were issued to this ticket. Return them to inventory before deleting it.");
                    return RedirectToAction("Details", new { id });
                }

                _context.PhieuTiepNhans.Remove(phieu);
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();
                TempData["Success"] = QuanLySuCoMayTinh.Services.UiLanguage.Text(Request, $"Đã xóa phiếu #HD-{id:D4} thành công!", $"Ticket #HD-{id:D4} deleted.");
            }
            return RedirectToAction(nameof(Index));
        }

        // GET: Hiển thị form chốt phí và hoàn thành phiếu
        public async Task<IActionResult> ChotPhi(int? id)
        {
            if (id == null) return NotFound();

            var phieu = await _context.PhieuTiepNhans
                .Include(p => p.ThietBi).Include(p => p.KhachHang)
                .Include(p => p.ChiTietSuaChuas)
                    .ThenInclude(ct => ct.SuDungLinhKiens)
                        .ThenInclude(s => s.LinhKien)
                .FirstOrDefaultAsync(p => p.MaPhieu == id);

            if (phieu == null) return NotFound();
            if (!User.DuocSua(phieu)) return Forbid();
            if (phieu.TrangThai != "Đang sửa chữa")
            {
                TempData["ErrorMsg"] = QuanLySuCoMayTinh.Services.UiLanguage.Text(Request, "Chỉ chốt phí được khi phiếu đang sửa chữa.", "Charges can only be finalized while the ticket is in repair.");
                return RedirectToAction("Details", new { id });
            }

            // Tính tổng chi phí linh kiện đã xuất kho
            ViewBag.TongLinhKien = phieu.ChiTietSuaChuas?.Sum(ct => ct.ChiPhi) ?? 0;

            return View(phieu);
        }

        private async Task<IActionResult> TraLaiFormChotPhi(int id, string? tenCongViec, decimal tienCong, string loi)
        {
            var phieu = await _context.PhieuTiepNhans
                .Include(p => p.ThietBi).Include(p => p.KhachHang)
                .Include(p => p.ChiTietSuaChuas).ThenInclude(ct => ct.SuDungLinhKiens).ThenInclude(s => s.LinhKien)
                .FirstAsync(p => p.MaPhieu == id);
            ModelState.AddModelError(string.Empty, loi);
            ViewBag.TongLinhKien = phieu.ChiTietSuaChuas.Sum(ct => ct.ChiPhi);
            ViewBag.TenCongViec = tenCongViec;
            ViewBag.TienCong = tienCong;
            Response.StatusCode = StatusCodes.Status400BadRequest;
            return View("ChotPhi", phieu);
        }

        // POST: Cập nhật phí sửa chữa và đổi trạng thái
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChotPhi(int id, string? tenCongViec, decimal tienCong)
        {
            // Khóa phiếu trước khi đọc trạng thái để các lần chốt gửi cùng lúc không cùng ghi tiền công (R29).
            await using var transaction = await _context.Database.BeginTransactionAsync();
            var phieu = await _context.KhoaPhieuAsync(id);

            if (phieu == null) return NotFound();
            if (!User.DuocSua(phieu)) return Forbid();
            if (phieu.TrangThai == "Hoàn thành")
            {
                Response.StatusCode = StatusCodes.Status409Conflict;
                ViewBag.ThongBao = QuanLySuCoMayTinh.Services.UiLanguage.Text(Request, "Phiếu đã hoàn thành, phí không được chốt lại.", "This ticket is already complete. Charges were not finalized again.");
                return View("~/Views/Home/TrangThai.cshtml", StatusCodes.Status409Conflict);
            }

            tenCongViec = string.IsNullOrWhiteSpace(tenCongViec) ? null : tenCongViec.Trim();
            var loi = phieu.TrangThai != "Đang sửa chữa" ? QuanLySuCoMayTinh.Services.UiLanguage.Text(Request, "Chỉ chốt phí được khi phiếu đang sửa chữa.", "Charges can only be finalized while the ticket is in repair.")
                : !ModelState.IsValid || Request.TienCoDau("tienCong") || tienCong < 0 || tienCong > 999_999_999_999m || tienCong != decimal.Truncate(tienCong)
                    ? QuanLySuCoMayTinh.Services.UiLanguage.Text(Request, "Tiền công phải là số nguyên từ 0 trở lên.", "Labor cost must be a whole number of 0 or more.")
                : tenCongViec?.Length > 255 ? QuanLySuCoMayTinh.Services.UiLanguage.Text(Request, "Tên công việc tối đa 255 ký tự.", "The labor description is limited to 255 characters.")
                : null;
            if (loi != null) return await TraLaiFormChotPhi(id, tenCongViec, tienCong, loi);

            // Cập nhật trạng thái Hoàn thành (Bước 5). Chốt phí không xác minh nguyên nhân hoặc tự nâng nguồn nhãn.
            phieu.TrangThai = "Hoàn thành";

            // Chỉ thêm dòng tiền công nếu có giá trị > 0
            if (tienCong > 0)
            {
                _context.Add(new ChiTietSuaChua
                {
                    MaPhieu = id,
                    TenHangMuc = tenCongViec ?? "Tiền công sửa chữa",
                    ChiPhi = tienCong
                });
            }

            await _context.SaveChangesAsync();

            // Tính tổng để hiện thị thông báo
            var tongPhi = await _context.ChiTietSuaChuas
                .Where(ct => ct.MaPhieu == id)
                .SumAsync(ct => ct.ChiPhi);
            await transaction.CommitAsync();

            TempData["Success"] = QuanLySuCoMayTinh.Services.UiLanguage.Text(Request, $"Đã chốt phí {tongPhi:N0}đ và hoàn thành phiếu #HD-{id:D4}!", $"Charges of {tongPhi:N0} VND finalized. Ticket #HD-{id:D4} is complete.");
            TempData["PlayCompletedSound"] = true;
            return RedirectToAction("Details", new { id = id });
        }

        // GET: Xuất danh sách phiếu ra file Excel (CSV)
        public async Task<IActionResult> ExportExcel(string searchString, string trangThai)
        {
            var query = _context.PhieuTiepNhans
                .Include(p => p.ThietBi).Include(p => p.KhachHang)
                .Include(p => p.User_KTV)
                .LocDanhSach(searchString, trangThai); // cùng bộ lọc với màn hình danh sách

            var danhSachPhieu = await query.ToListAsync();

            var builder = new System.Text.StringBuilder();
            builder.AppendLine("Mã phiếu,Khách hàng,Số điện thoại,Thiết bị,KTV Tiếp nhận,Ngày nhận,Trạng thái");

            foreach (var item in danhSachPhieu)
            {
                var maPhieu = $"HD-{item.MaPhieu:D4}";
                var tenKhachHang = item.KhachHang?.HoTen ?? "Khách lẻ";
                var sdt = item.KhachHang?.SDT ?? "";
                var thietBi = item.ThietBi?.TenTB ?? "";
                var ktv = item.User_KTV?.FullName ?? "N/A";
                var ngayNhan = item.NgayNhan.ToString("dd/MM/yyyy HH:mm");
                var trangThaiPhieu = item.TrangThai;

                // Bọc trong dấu ngoặc kép để tránh lỗi tách cột khi dữ liệu chứa dấu phẩy
                builder.AppendLine($"\"{maPhieu}\",\"{tenKhachHang}\",\"{sdt}\",\"{thietBi}\",\"{ktv}\",\"{ngayNhan}\",\"{trangThaiPhieu}\"");
            }

            // Đính kèm BOM (Byte Order Mark) để Excel hiểu đây là file UTF-8 (Chống lỗi font tiếng Việt)
            var data = System.Text.Encoding.UTF8.GetPreamble().Concat(System.Text.Encoding.UTF8.GetBytes(builder.ToString())).ToArray();

            return File(data, "text/csv", $"DanhSachPhieu_{DateTime.Now:yyyyMMdd_HHmmss}.csv");
        }

        // ═══════════════════════════════════════════════════════════════════════
        // BƯỚC 2: NHẬN CA KIỂM TRA (KTV bấm nhận ca → khóa định danh KTV)
        // ═══════════════════════════════════════════════════════════════════════
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> NhanCa(int id)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync();
            var phieu = await _context.KhoaPhieuAsync(id);
            if (phieu == null) return NotFound();

            // Chỉ cho nhận ca khi phiếu đang "Chờ khám"
            if (phieu.TrangThai != "Chờ khám")
            {
                TempData["ErrorMsg"] = "Phiếu này không ở trạng thái \"Chờ khám\", không thể nhận ca.";
                return RedirectToAction("Details", new { id });
            }

            var ktvId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            // Chuyển trạng thái và khóa KTV vào phiếu
            phieu.TrangThai = "Đang kiểm tra";
            phieu.MaUser_KTV = int.Parse(ktvId!);
            _context.Update(phieu);

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            TempData["Success"] = $"Bạn đã nhận ca kiểm tra phiếu #HD-{id:D4} thành công!";
            return RedirectToAction("Index", "TroLyChanDoan", new { maPhieu = id });
        }

        // ═══════════════════════════════════════════════════════════════════════
        // BƯỚC 5: ĐÁNH GIÁ DỊCH VỤ (Khách hàng/KTV chấm sao + bình luận)
        // ═══════════════════════════════════════════════════════════════════════
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DanhGia(int id, int soSao, string? binhLuan)
        {
            var phieu = await _context.PhieuTiepNhans
                .Include(p => p.DanhGiaDichVu)
                .FirstOrDefaultAsync(p => p.MaPhieu == id);

            if (phieu == null) return NotFound();

            // Chỉ cho đánh giá khi phiếu đã "Hoàn thành"
            if (phieu.TrangThai != "Hoàn thành")
            {
                TempData["ErrorMsg"] = QuanLySuCoMayTinh.Services.UiLanguage.Text(Request, "Chỉ có thể đánh giá phiếu đã hoàn thành.", "Only completed tickets can be rated.");
                return RedirectToAction("Details", new { id });
            }

            // Ràng buộc 1:1: Mỗi phiếu chỉ được đánh giá 1 lần
            if (phieu.DanhGiaDichVu != null)
            {
                TempData["ErrorMsg"] = QuanLySuCoMayTinh.Services.UiLanguage.Text(Request, "Phiếu này đã được đánh giá trước đó.", "This ticket has already been rated.");
                return RedirectToAction("Details", new { id });
            }

            // Validate số sao
            if (soSao < 1 || soSao > 5)
            {
                TempData["ErrorMsg"] = QuanLySuCoMayTinh.Services.UiLanguage.Text(Request, "Số sao phải từ 1 đến 5.", "Choose a rating from 1 to 5 stars.");
                return RedirectToAction("Details", new { id });
            }

            if (binhLuan?.Trim().Length > 1000)
            {
                TempData["ErrorMsg"] = QuanLySuCoMayTinh.Services.UiLanguage.Text(Request, "Nhận xét tối đa 1.000 ký tự.", "Comments are limited to 1,000 characters.");
                return RedirectToAction("Details", new { id });
            }
            if (!await LuuDanhGia(id, soSao, binhLuan))
            {
                TempData["ErrorMsg"] = QuanLySuCoMayTinh.Services.UiLanguage.Text(Request, "Phiếu này đã được đánh giá trước đó.", "This ticket has already been rated.");
                return RedirectToAction("Details", new { id });
            }

            TempData["Success"] = QuanLySuCoMayTinh.Services.UiLanguage.Text(Request, $"Cảm ơn bạn đã đánh giá {soSao} sao cho phiếu #HD-{id:D4}!", $"Thank you for rating ticket #HD-{id:D4} ({soSao}/5).");
            return RedirectToAction("Details", new { id });
        }

        // ═══════════════════════════════════════════════════════════════════════
        // ĐÁNH GIÁ CÔNG KHAI (Khách hàng quét QR trên hóa đơn, không cần đăng nhập)
        // ═══════════════════════════════════════════════════════════════════════
        [AllowAnonymous]
        public async Task<IActionResult> DanhGiaPublic(int? id)
        {
            if (id == null) return NotFound();

            var phieu = await _context.PhieuTiepNhans
                .Include(p => p.ThietBi).Include(p => p.KhachHang)
                .Include(p => p.User_KTV)
                .Include(p => p.DanhGiaDichVu)
                .FirstOrDefaultAsync(p => p.MaPhieu == id);

            if (phieu == null) return NotFound();

            ViewBag.TenKhachRutGon = RutGonTen(phieu.KhachHang?.HoTen);
            return View(phieu);
        }

        /// <summary>Trang đánh giá mở không cần đăng nhập và mã phiếu tăng dần, nên chỉ hiện tên gọi và chữ cái đầu của các phần còn lại.</summary>
        private static string RutGonTen(string? hoTen)
        {
            var tu = (hoTen ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries);
            return tu.Length switch
            {
                0 => "Khách lẻ",
                1 => tu[0][..1] + "***",
                _ => string.Join(" ", tu[..^1].Select(t => t[..1] + ".")) + " " + tu[^1]
            };
        }

        /// <summary>Lưu đánh giá; trả về false khi phiếu đã có đánh giá, kể cả khi hai yêu cầu đến cùng lúc.</summary>
        private async Task<bool> LuuDanhGia(int id, int soSao, string? binhLuan)
        {
            _context.DanhGiaDichVus.Add(new DanhGiaDichVu
            {
                MaPhieu = id,
                SoSao = soSao,
                BinhLuan = string.IsNullOrWhiteSpace(binhLuan) ? null : binhLuan.Trim(),
                NgayDG = DateTime.Now
            });
            try
            {
                await _context.SaveChangesAsync();
                return true;
            }
            catch (DbUpdateException ex) when (ex.InnerException is Microsoft.Data.SqlClient.SqlException { Number: 2601 or 2627 })
            {
                _context.ChangeTracker.Clear();
                return false;
            }
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting(Services.BaoMat.CongKhai)]
        public async Task<IActionResult> DanhGiaPublic(int id, int soSao, string? binhLuan)
        {
            Task<PhieuTiepNhan?> Nap() => _context.PhieuTiepNhans
                .Include(p => p.ThietBi).Include(p => p.KhachHang)
                .Include(p => p.User_KTV)
                .Include(p => p.DanhGiaDichVu)
                .FirstOrDefaultAsync(p => p.MaPhieu == id);

            var phieu = await Nap();
            if (phieu == null) return NotFound();
            ViewBag.TenKhachRutGon = RutGonTen(phieu.KhachHang?.HoTen);

            if (phieu.TrangThai != "Hoàn thành")
            {
                ViewBag.ErrorMsg = "Phiếu chưa hoàn thành, không thể đánh giá.";
                return View(phieu);
            }

            if (phieu.DanhGiaDichVu != null)
            {
                ViewBag.AlreadyRated = true;
                return View(phieu);
            }

            if (soSao < 1 || soSao > 5 || binhLuan?.Trim().Length > 1000)
            {
                ViewBag.ErrorMsg = soSao < 1 || soSao > 5 ? "Số sao phải từ 1 đến 5." : "Nhận xét tối đa 1.000 ký tự.";
                Response.StatusCode = StatusCodes.Status400BadRequest;
                return View(phieu);
            }

            if (await LuuDanhGia(id, soSao, binhLuan)) ViewBag.ThankYou = true;
            else
            {
                ViewBag.AlreadyRated = true;
                phieu = await Nap();
            }

            return View(phieu);
        }
    }
}
