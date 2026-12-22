using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLySuCoMayTinh.Data;
using QuanLySuCoMayTinh.Models;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.ML;

namespace QuanLySuCoMayTinh.Controllers
{
    [Authorize(Roles="Admin KTV,KTV")]
    public partial class TroLyChanDoanController : Controller
    {
        private static uint[]? _labelCache;
        private static DateTime _labelCacheStamp;

        private readonly ApplicationDbContext _context;
        private readonly Services.TrieuChungMatcher _matcher;
        private readonly Services.ChanDoanAIService _ai;

        public TroLyChanDoanController(ApplicationDbContext context, Services.TrieuChungMatcher matcher, Services.ChanDoanAIService ai)
        {
            _context = context;
            _matcher = matcher;
            _ai = ai;
        }

        // GET: gợi ý triệu chứng từ mô tả tự do (tiếng Việt hoặc tiếng Anh); KTV vẫn là người tích chọn.
        [HttpGet]
        [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting(Services.BaoMat.GoiAI)]
        public Task<IActionResult> GoiYTrieuChung(string? moTa) => TimTrieuChung(moTa, 2000);

        [HttpPost, ValidateAntiForgeryToken]
        [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting(Services.BaoMat.GoiAI)]
        public Task<IActionResult> GoiYTuGhiChu(string? moTa) => TimTrieuChung(moTa, 3001);

        private async Task<IActionResult> TimTrieuChung(string? moTa, int maxLength)
        {
            if (moTa?.Length > maxLength) return BadRequest();
            if (!_matcher.SanSang) return Json(new { sanSang = false, ketQua = Array.Empty<object>() });
            var dm = (await _context.TrieuChungs.AsNoTracking().ToListAsync()).Select(t => (t.MaTC, t.TenTC, (string?)t.MoTa)).ToList();
            var khop = _matcher.GoiY(moTa, dm);
            var kq = khop.Select(x => new { ma = x.MaTC, ten = x.Ten, doTuongDong = Math.Round(x.DoTuongDong, 3) });
            var nhom = _ai.Top3Nhom(moTa).Select(n => new { ma = n.Ma, ten = n.Ten, xacSuat = Math.Round(n.XacSuat, 3) });
            return Json(new { sanSang = true, ketQua = kq, nhomLoi = nhom });
        }

        // GET: Hiển thị giao diện Trợ lý chẩn đoán
        public async Task<IActionResult> Index(int? maPhieu)
        {
            // 1. Phiếu chọn được: phiếu "Chờ khám" (ai cũng nhận ca được) và phiếu "Đang kiểm tra" mình được sửa
            var laAdmin = User.IsInRole("Admin KTV");
            _ = int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var actor);
            var danhSachPhieu = await _context.PhieuTiepNhans
                .Include(p => p.ThietBi).Include(p => p.KhachHang).Include(p => p.User_KTV)
                .Where(p => p.TrangThai == "Chờ khám" || (p.TrangThai == "Đang kiểm tra" && (laAdmin || p.MaUser_KTV == actor)))
                .OrderBy(p => p.NgayNhan)
                .ToListAsync();

            // Phiếu mở bằng đường dẫn: nạp thêm nếu đang sửa chữa và được sửa (chẩn đoán lại), còn không thì báo ngay lý do.
            if (maPhieu.HasValue && danhSachPhieu.All(p => p.MaPhieu != maPhieu))
            {
                var phieu = await _context.PhieuTiepNhans
                    .Include(p => p.ThietBi).Include(p => p.KhachHang).Include(p => p.User_KTV)
                    .FirstOrDefaultAsync(p => p.MaPhieu == maPhieu);
                if (phieu != null && phieu.TrangThai == "Đang sửa chữa" && User.DuocSua(phieu)) danhSachPhieu.Insert(0, phieu);
                else
                {
                    ViewBag.CanhBaoPhieu = phieu == null
                        ? Services.UiLanguage.Text(Request, $"Không tìm thấy phiếu #HD-{maPhieu:D4}.", $"Ticket #HD-{maPhieu:D4} was not found.")
                        : phieu.TrangThai == "Hoàn thành"
                            ? Services.UiLanguage.Text(Request, $"Phiếu #HD-{maPhieu:D4} đã hoàn thành nên không chẩn đoán lại được.", $"Ticket #HD-{maPhieu:D4} is complete and cannot be diagnosed again.")
                            : Services.UiLanguage.Text(Request, $"Phiếu #HD-{maPhieu:D4} do {phieu.User_KTV?.FullName} phụ trách. Bạn xem được phiếu nhưng không chẩn đoán được.", $"Ticket #HD-{maPhieu:D4} is assigned to {phieu.User_KTV?.FullName}. You can view it but not diagnose it.");
                    ViewBag.CoPhieuDeXem = phieu != null;
                }
            }
            ViewBag.DanhSachPhieu = danhSachPhieu;
            // Mô tả của khách chỉ điền sẵn khi mở trang; lần gửi lại biểu mẫu giữ đúng chữ người dùng đã để.
            if (HttpMethods.IsGet(Request.Method))
                ViewBag.MoTaTuDo = MoTaChoTroLy(danhSachPhieu.FirstOrDefault(p => p.MaPhieu == maPhieu)?.MoTaSuCo);

            // 2. Lôi hết nguyên cái Từ điển Triệu chứng ra để làm mấy cái checkbox
            var danhSachTrieuChung = await _context.TrieuChungs.ToListAsync();

            ViewBag.DanhMucLoi = await _context.MaLois.AsNoTracking()
                .Where(l => l.Status)
                .Select(l => new { id = l.MaLoiID, name = l.TenLoi, symptoms = l.TrieuChungLois.Select(t => t.MaTC).ToList() })
                .ToListAsync();
            ViewBag.SelectedMaPhieu = maPhieu;
            
            // Chỉ định rõ tên view: khi XuLyChanDoan gọi lại Index (chưa chọn triệu chứng) thì không bị tìm view "XuLyChanDoan".
            return View("Index", danhSachTrieuChung);
        }

        /// <summary>Mô tả sự cố của phiếu, cắt vừa ô mô tả của trợ lý (2.000 ký tự).</summary>
        public static string MoTaChoTroLy(string? moTa)
        {
            var s = (moTa ?? "").ReplaceLineEndings("\n").Trim();
            return s.Length <= 2000 ? s : s[..(char.IsHighSurrogate(s[1999]) ? 1999 : 2000)];
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> ChanDoanLai(int maPhieu, string? moTaTuDo, string? ghiChuChanDoan, int[] selectedTrieuChungs)
        {
            // Trình duyệt gửi xuống dòng thành 2 ký tự trong khi ô nhập đếm 1, nên phải quy về 1 trước khi so giới hạn.
            (moTaTuDo, ghiChuChanDoan) = (moTaTuDo?.ReplaceLineEndings("\n"), ghiChuChanDoan?.ReplaceLineEndings("\n"));
            if (moTaTuDo?.Length > 2000 || ghiChuChanDoan?.Length > 1000) return BadRequest();
            ViewBag.MoTaTuDo = moTaTuDo;
            ViewBag.GhiChuChanDoan = ghiChuChanDoan;
            ViewBag.DaChon = (selectedTrieuChungs ?? []).ToHashSet();
            return await Index(maPhieu);
        }

        // POST: Xử lý chẩn đoán dựa trên triệu chứng được chọn
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting(Services.BaoMat.GoiAI)]
        public async Task<IActionResult> XuLyChanDoan(int maPhieu, int[] selectedTrieuChungs, string? moTaTuDo = null, string? ghiChuChanDoan = null)
        {
            var phieu = await _context.PhieuTiepNhans
                .Include(p => p.ThietBi).Include(p => p.KhachHang)
                .Include(p => p.User_KTV)
                .FirstOrDefaultAsync(p => p.MaPhieu == maPhieu);

            if (phieu == null) return NotFound();

            (moTaTuDo, ghiChuChanDoan) = (moTaTuDo?.ReplaceLineEndings("\n"), ghiChuChanDoan?.ReplaceLineEndings("\n"));
            ViewBag.MoTaTuDo = moTaTuDo;
            ViewBag.GhiChuChanDoan = ghiChuChanDoan;
            // Không được sửa phiếu thì báo ngay, không để làm hết chẩn đoán rồi mới bị chặn khi chốt.
            if (!User.DuocSua(phieu) || phieu.TrangThai == "Hoàn thành")
            {
                ViewBag.DaChon = (selectedTrieuChungs ?? []).ToHashSet();
                if (phieu.TrangThai == "Chờ khám")
                    ModelState.AddModelError(string.Empty, Services.UiLanguage.Text(Request, "Hãy nhận ca phiếu này trước khi chẩn đoán.", "Accept this ticket before diagnosing it."));
                return await Index(maPhieu);
            }
            if (moTaTuDo?.Length > 2000 || ghiChuChanDoan?.Length > 1000)
            {
                ViewBag.DaChon = (selectedTrieuChungs ?? []).ToHashSet();
                ModelState.AddModelError(string.Empty, Services.UiLanguage.Text(Request,
                    "Mô tả tối đa 2.000 ký tự và ghi chú tối đa 1.000 ký tự.",
                    "Use up to 2,000 characters for the description and 1,000 for the note."));
                return await Index(maPhieu);
            }
            selectedTrieuChungs = (selectedTrieuChungs ?? []).Distinct().ToArray();
            if (selectedTrieuChungs.Length == 0)
            {
                ModelState.AddModelError(string.Empty, QuanLySuCoMayTinh.Services.UiLanguage.Text(Request, "Vui lòng chọn ít nhất 1 triệu chứng để chẩn đoán.", "Select at least one symptom to start diagnosis."));
                return await Index(maPhieu);
            }

            var moTaPhanTich = string.Join("\n", new[] { moTaTuDo?.Trim(), ghiChuChanDoan?.Trim() }
                .Where(x => !string.IsNullOrWhiteSpace(x)));
            var mapDiem = await _context.TrieuChungLois
                .Where(tl => selectedTrieuChungs.Contains(tl.MaTC))
                .GroupBy(tl => tl.MaLoi)
                .Select(g => new { MaLoi = g.Key, Diem = g.Count() })
                .ToDictionaryAsync(x => x.MaLoi, x => x.Diem);

            var danhMuc = await _context.MaLois.AsNoTracking().Where(l => l.Status).OrderBy(l => l.TenLoi).ToListAsync();
            var danhSachLoi = danhMuc.Where(l => mapDiem.ContainsKey(l.MaLoiID))
                .OrderByDescending(l => mapDiem[l.MaLoiID]).ThenBy(l => l.MaLoiID).ToList();

            var goiY = danhSachLoi
                .Select(ml => new Models.ViewModels.GoiYLoiViewModel
                {
                    MaLoiID = ml.MaLoiID,
                    TenLoi = ml.TenLoi,
                    PhanLoai = ml.PhanLoai,
                    Diem = mapDiem[ml.MaLoiID],
                    GiaiPhaps = new List<GiaiPhap>()
                })
                .ToList();

            var trieuChungDaChon = await _context.TrieuChungs
                .Where(tc => selectedTrieuChungs.Contains(tc.MaTC))
                .ToListAsync();

            // --- LÕI HỌC MÁY: khi KTV nhập mô tả, xếp hạng mã lỗi = số triệu chứng khớp + 2 × tương đồng nhóm lỗi do mô hình dự đoán ---
            var nhomLoiAI = new List<Services.NhomLoiDuDoan>();
            bool daXepHangLai = false;
            if (!string.IsNullOrWhiteSpace(moTaPhanTich) &&
                (_ai.SanSang || Services.ChanDoanAIService.CoMaDung(moTaPhanTich)))
            {
                var lienKet = await _context.TrieuChungLois.AsNoTracking().ToListAsync();
                var tcCuaLoi = lienKet.GroupBy(x => x.MaLoi).ToDictionary(g => g.Key, g => g.Select(x => x.MaTC).ToHashSet());
                var xh = _ai.XepHang(moTaPhanTich, selectedTrieuChungs,
                    danhMuc.ToDictionary(l => l.MaLoiID, l => l.TenLoi), tcCuaLoi);
                var byId = danhMuc.ToDictionary(l => l.MaLoiID);
                if (!_ai.SanSang)
                {
                    var uTien = xh.FirstOrDefault(x => x.KhopMaDung);
                    var loiKhop = goiY.FirstOrDefault(x => x.MaLoiID == uTien?.MaLoi);
                    if (loiKhop != null)
                    {
                        loiKhop.KhopMaDung = true;
                        goiY.Remove(loiKhop);
                        goiY.Insert(0, loiKhop);
                    }
                }
                else
                {
                    daXepHangLai = true;
                    // Filter the display, not the input to the confidence estimator.
                    var phuHop = xh.Where(x => danhSachLoi.Count == 0 || x.SoTrieuChungKhop > 0).Take(5);
                    goiY = phuHop.Select(x => new Models.ViewModels.GoiYLoiViewModel
                    {
                        MaLoiID = x.MaLoi, TenLoi = byId[x.MaLoi].TenLoi, PhanLoai = byId[x.MaLoi].PhanLoai, Diem = x.SoTrieuChungKhop,
                        DoTuongDongNhomAI = Math.Round(x.DoTuongDongNhom, 3), XacSuatMaLoiAI = Math.Round(x.XacSuatTrucTiep, 3), SoTrieuChungKhop = x.SoTrieuChungKhop, KhopMaDung = x.KhopMaDung,
                        GiaiPhaps = new List<GiaiPhap>()
                    }).ToList();
                    if (xh.Count > 1 && !xh[0].KhopMaDung && goiY.FirstOrDefault()?.MaLoiID == xh[0].MaLoi)
                    {
                        var bien = xh[0].Diem - xh[1].Diem; goiY[0].BienDiemAI = Math.Round(bien, 2);
                        var (mucTc, pDung) = _ai.DoTinCay(xh, moTaPhanTich, selectedTrieuChungs.Length); goiY[0].DoTinCayAI = mucTc; goiY[0].XacSuatDungAI = pDung.HasValue ? Math.Round(pDung.Value, 3) : null;
                    }
                    nhomLoiAI = _ai.Top3Nhom(moTaPhanTich);
                }
            }

            // --- HYBRID AI: GỌI ML.NET ---
            var features = new float[500];
            foreach (var tc in selectedTrieuChungs)
            {
                if (tc > 0 && tc < 500) features[tc] = 1.0f;
            }
            Models.ML.ChanDoanPrediction? mlPrediction = null;
            uint[] classLabels = null;

            try
            {
                var predictionEngine = HttpContext.RequestServices.GetService<Microsoft.Extensions.ML.PredictionEnginePool<Models.ML.ChanDoanData, Models.ML.ChanDoanPrediction>>();
                if (predictionEngine != null)
                {
                    var data = new Models.ML.ChanDoanData { Features = features };
                    mlPrediction = predictionEngine.Predict("DiagnosticModel", data);

                    // Lấy KeyValues (mapping từ index của mảng Score sang MaLoiThucTe)
                    var modelPath = System.IO.Path.Combine(Services.ModelPaths.Root(HttpContext.RequestServices.GetRequiredService<IConfiguration>(), Directory.GetCurrentDirectory()), "ActiveModel.zip");
                    if (System.IO.File.Exists(modelPath))
                    {
                        // Thứ tự lớp lấy từ chú giải TrainingLabelValues của cột Score trong LƯỢC ĐỒ ĐẦU RA của mô hình (Model.Load chỉ trả lược đồ đầu vào).
                        // Cache theo thời điểm sửa file ActiveModel.zip để không nạp lại mô hình ở mỗi lượt chẩn đoán.
                        var stamp = System.IO.File.GetLastWriteTimeUtc(modelPath);
                        if (_labelCacheStamp != stamp || _labelCache == null)
                        {
                            var mlContext = new Microsoft.ML.MLContext();
                            var activeModel = mlContext.Model.Load(modelPath, out var inSchema);
                            var outSchema = activeModel.GetOutputSchema(inSchema);
                            Microsoft.ML.Data.VBuffer<uint> trainingLabels = default;
                            outSchema["Score"].Annotations.GetValue("TrainingLabelValues", ref trainingLabels);
                            _labelCache = trainingLabels.DenseValues().ToArray();
                            _labelCacheStamp = stamp;
                        }
                        classLabels = _labelCache;
                    }
                }
            }
            catch (Exception ex)
            {
                // Fallback: nếu không có/không đọc được ActiveModel.zip thì dùng Rule-based; ghi log để không nuốt lỗi im lặng.
                Console.Error.WriteLine("[AI] Không dùng được mô hình đang kích hoạt: " + ex.Message);
            }

            if (mlPrediction?.Scores is { } scores && classLabels is not null && scores.Length == classLabels.Length)
            {
                // Extract Top 3 predictions
                var activeFaultIds = danhMuc.Select(l => l.MaLoiID).ToList();
                var activeFaultSet = activeFaultIds.ToHashSet();
                var topPredictions = scores
                    .Select((score, index) => new Tuple<int, float>((int)classLabels[index], score))
                    .Where(x => activeFaultSet.Contains(x.Item1) && float.IsFinite(x.Item2))
                    .OrderByDescending(x => x.Item2)
                    .Take(3)
                    .ToList();

                // Assign to ViewBag for UI
                ViewBag.TopAIPredictions = topPredictions;
                var activeInfo = await _context.MLModelInfos.AsNoTracking()
                    .FirstOrDefaultAsync(m => m.DangSuDung && m.LoaiBaiToan == "CHAN_DOAN_TRIEU_CHUNG_MA_LOI");
                bool aiKhoiTao = activeInfo == null || Services.ModelGate.ChuaKiemChung(activeInfo);
                ViewBag.AIKhoiTao = aiKhoiTao;

                var predictedMaLoi = (int)mlPrediction.PredictedMaLoi;
                if (activeFaultSet.Contains(predictedMaLoi) && topPredictions.Any(x => x.Item1 == predictedMaLoi))
                {
                    var reference = goiY.FirstOrDefault(x => x.MaLoiID == predictedMaLoi);
                    if (reference != null)
                        reference.IsAIPredicted = true;

                    // A verified legacy model can break ties in the rules-only flow.
                    // Keep the hybrid rank and its confidence paired.
                    if (!aiKhoiTao && !daXepHangLai && reference != null && goiY.Count > 0 &&
                        reference.Diem == goiY[0].Diem && !goiY[0].KhopMaDung)
                    {
                        goiY.Remove(reference);
                        goiY.Insert(0, reference);
                    }
                }
            }

            // AI suggestions are read-only. Only an explicit KTV action writes CT_LOI.
            ViewBag.GiaiPhapLuaChon = await _context.GiaiPhaps.Where(g=>g.Status).OrderBy(g=>g.MaGP).ToListAsync();
            // Keep every active rule match, even when the model only returns its top five.
            var lienQuan = goiY.Where(l => mapDiem.ContainsKey(l.MaLoiID))
                .Select(l => l.MaLoiID).Concat(danhSachLoi.Select(l => l.MaLoiID)).Distinct().ToList();
            var dau = goiY.FirstOrDefault();
            int? goiYChon = lienQuan.Count == 1 ? lienQuan[0] : null;
            if (dau != null && lienQuan.Contains(dau.MaLoiID) &&
                (dau.KhopMaDung || dau.DoTinCayAI == "Cao" ||
                 lienQuan.Where(id => id != dau.MaLoiID).All(id => mapDiem[id] < dau.Diem)))
                goiYChon = dau.MaLoiID;

            var daXacMinh = await _context.LichSuChanDoans
                .Where(h => h.MaPhieu == maPhieu && h.TrangThaiXacMinh == "Đã xác minh" && h.MaLoiThucTe != null)
                .Select(h => h.MaLoiThucTe!.Value).ToListAsync();
            var loiTrenPhieu = await _context.ChiTietLois.AsNoTracking().Where(c => c.MaPhieu == maPhieu).OrderBy(c => c.MaLoi)
                .Select(c => new Models.ViewModels.LoiTrenPhieu(c.MaLoi, c.MaLoiNavigation.TenLoi, c.MaGiaiPhap, daXacMinh.Contains(c.MaLoi))).ToListAsync();

            var thuTu = lienQuan.Select((id, index) => (id, index)).ToDictionary(x => x.id, x => x.index);
            var vm = new Models.ViewModels.KetQuaChanDoanViewModel
            {
                MaPhieu = phieu.MaPhieu,
                Phieu = phieu,
                TrieuChungs = trieuChungDaChon,
                GoiYLoi = goiY,
                DanhMucLoi = danhMuc.OrderBy(l => thuTu.GetValueOrDefault(l.MaLoiID, int.MaxValue)).ToList(),
                MaLoiLienQuan = lienQuan.ToHashSet(),
                MaLoiGoiY = goiYChon,
                GhiChuChanDoan = ghiChuChanDoan?.Trim(),
                NhomLoiAI = nhomLoiAI,
                LoiTrenPhieu = loiTrenPhieu,
                MoTaTuDo = string.IsNullOrWhiteSpace(moTaTuDo) ? null : moTaTuDo
            };

            return View("KetQua", vm);
        }

        public sealed record ThongKeTuChot(int SoCaTuChot, int SoCaBiSuaLai, double TiLeSuaLai, bool TamDung, string LyDo);
        private const int MinCaGiamSat = 10; private const double NguongSuaLai = 0.30;

        /// <summary>
        /// Giám sát AI tự chốt từ nhật ký (không cần người chấm): một ca tự chốt bị coi là "sửa lại" nếu mã lỗi hiện tại của phiếu khác mã AI chốt,
        /// hoặc nguyên nhân thực tế đã xác minh khác mã AI chốt. Xét 100 ca tự chốt gần nhất; từ 10 ca trở lên mà tỉ lệ sửa lại &gt; 30% thì TỰ TẠM DỪNG tự chốt.
        /// </summary>
        private Task<ThongKeTuChot> TinhThongKeTuChot() => Task.FromResult(new ThongKeTuChot(0,0,0,true,"Đã tắt theo ERD: AI gợi ý, KTV chốt."));

        [HttpGet]
        [Authorize(Roles = "Admin KTV")]
        public async Task<IActionResult> ThongKeTuChotAI() => Json(await TinhThongKeTuChot());

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChotDonSuaChua(int MaPhieu, int? MaLoi, string? TenLoi, int[]? TrieuChungIds, string[]? TrieuChungNames, bool tuDongAI = false, double? bienDiemAI = null, double? xacSuatDungAI = null, int[]? MaLoiIds = null, int[]? MaGiaiPhapIds = null, string? ghiChuChanDoan = null, int[]? MaLoiGo = null)
        {
            ghiChuChanDoan = ghiChuChanDoan?.ReplaceLineEndings("\n");
            if (ghiChuChanDoan?.Length > 1000) return BadRequest(Services.UiLanguage.Text(Request,
                "Ghi chú tối đa 1.000 ký tự.", "Notes must be at most 1,000 characters."));
            if (tuDongAI) return BadRequest("Tự chốt AI đã bị vô hiệu hóa.");
            if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var actor)) return Forbid();
            await using var transaction = await _context.Database.BeginTransactionAsync();
            var phieu = await _context.KhoaPhieuAsync(MaPhieu);
            if (phieu == null) return NotFound();
            if (!User.IsInRole("Admin KTV") && phieu.MaUser_KTV != actor) return Forbid();
            if (phieu.TrangThai == "Hoàn thành") return Conflict("Phiếu đã hoàn thành.");
            await _context.Entry(phieu).Collection(p => p.ChiTietLois).LoadAsync();
            if (TrieuChungIds == null || TrieuChungIds.Length == 0) return BadRequest("Cần ít nhất một triệu chứng.");
            if (MaLoiIds == null || MaGiaiPhapIds == null || MaLoiIds.Length==0 || MaLoiIds.Length!=MaGiaiPhapIds.Length || MaLoiIds.Distinct().Count()!=MaLoiIds.Length) return BadRequest("KTV phải chọn từng lỗi và giải pháp tương ứng.");
            if (await _context.MaLois.CountAsync(x=>x.Status && MaLoiIds.Contains(x.MaLoiID)) != MaLoiIds.Length || await _context.GiaiPhaps.CountAsync(x=>x.Status && MaGiaiPhapIds.Contains(x.MaGP)) != MaGiaiPhapIds.Distinct().Count()) return BadRequest("Lỗi hoặc giải pháp không hợp lệ.");
            var symptoms = await _context.TrieuChungs.Where(x=>(TrieuChungIds ?? Array.Empty<int>()).Contains(x.MaTC)).OrderBy(x=>x.MaTC).ToListAsync();
            if (symptoms.Count != (TrieuChungIds ?? Array.Empty<int>()).Distinct().Count()) return BadRequest("Triệu chứng không hợp lệ.");

            // Gỡ lỗi chọn sai: chỉ gỡ đúng những lỗi KTV đánh dấu; lỗi đang là nguyên nhân đã xác minh phải giữ lại (R30).
            var maGo = (MaLoiGo ?? []).ToHashSet();
            if (maGo.Overlaps(MaLoiIds)) return this.TrangLoi(400, "Một lỗi không thể vừa gỡ vừa chọn lại.", "A fault cannot be removed and selected at the same time.");
            var daXacMinh = await _context.LichSuChanDoans
                .Where(h => h.MaPhieu == MaPhieu && h.TrangThaiXacMinh == "Đã xác minh" && h.MaLoiThucTe != null && maGo.Contains(h.MaLoiThucTe.Value))
                .Select(h => h.TenLoiThucTeLuuTru ?? "").FirstOrDefaultAsync();
            if (daXacMinh != null)
                return this.TrangLoi(409, $"Lỗi \"{daXacMinh}\" đã được xác minh là nguyên nhân thực tế nên không gỡ được. Muốn gỡ, hãy ghi lại kết quả kiểm tra để hủy xác minh trước.", $"\"{daXacMinh}\" is the verified cause and cannot be removed. Record a new retest result first to cancel the verification.");
            var loiGo = phieu.ChiTietLois.Where(x => maGo.Contains(x.MaLoi)).ToList();
            var tenLoiGo = await _context.MaLois.Where(x => loiGo.Select(g => g.MaLoi).Contains(x.MaLoiID)).Select(x => x.TenLoi).ToListAsync();
            _context.ChiTietLois.RemoveRange(loiGo);

            TrieuChungIds = symptoms.Select(x=>x.MaTC).ToArray();
            TrieuChungNames = symptoms.Select(x=>x.TenTC).ToArray();
            {
                for(int i=0;i<MaLoiIds.Length;i++) {
                    var detail=phieu.ChiTietLois.SingleOrDefault(x=>x.MaLoi==MaLoiIds[i]);
                    if(detail==null) phieu.ChiTietLois.Add(new ChiTietLoi {MaPhieu=MaPhieu,MaLoi=MaLoiIds[i],MaGiaiPhap=MaGiaiPhapIds[i]});
                    else detail.MaGiaiPhap=MaGiaiPhapIds[i];
                }
                if (!string.IsNullOrWhiteSpace(ghiChuChanDoan))
                {
                    var note = "[Chẩn đoán] " + ghiChuChanDoan.Trim();
                    phieu.GhiChuNoiBo = string.IsNullOrWhiteSpace(phieu.GhiChuNoiBo)
                        ? note : phieu.GhiChuNoiBo + Environment.NewLine + note;
                }
                phieu.TrangThai="Đang sửa chữa";
                // Lưu Lịch sử Chẩn đoán (Hybrid AI)
                var lsChanDoan = new LichSuChanDoan
                {
                    MaPhieu = MaPhieu,
                    TenLoiThucTeLuuTru = null, // Mã KTV chẩn đoán nằm ở phiếu; chưa có nguyên nhân được xác minh.
                    ThoiGian = DateTime.Now,
                    NguonDuLieu = QuanLySuCoMayTinh.Models.ML.TrainingDataSource.UserHistory
                };

                if (TrieuChungNames != null && TrieuChungNames.Any())
                {
                    // 1. Lấy mã lỗi RuleEngine
                    var symptomIds = TrieuChungIds;
                    var matchedRule = await _context.TrieuChungLois
                        .Where(tl => symptomIds.Contains(tl.MaTC) && tl.MaLoiNavigation != null && tl.MaLoiNavigation.Status)
                        .GroupBy(tl => tl.MaLoi)
                        .Select(g => new { MaLoi = g.Key, Diem = g.Count() })
                        .OrderByDescending(x => x.Diem).ThenBy(x => x.MaLoi)
                        .FirstOrDefaultAsync();

                    if (matchedRule != null)
                        lsChanDoan.MaLoiRule = matchedRule.MaLoi;

                    // 2. Lưu dự đoán ML.NET tại thời điểm chốt nếu mã lỗi còn được sử dụng.
                    var features = new float[500];
                    foreach (var tc in TrieuChungIds)
                    {
                        if (tc > 0 && tc < 500) features[tc] = 1.0f;
                    }
                    try
                    {
                        var predictionEngine = HttpContext.RequestServices.GetService<Microsoft.Extensions.ML.PredictionEnginePool<Models.ML.ChanDoanData, Models.ML.ChanDoanPrediction>>();
                        if (predictionEngine != null)
                        {
                            var data = new Models.ML.ChanDoanData { Features = features };
                            var pred = predictionEngine.Predict("DiagnosticModel", data);
                            if (pred is not null && pred.PredictedMaLoi > 0 && pred.PredictedMaLoi <= int.MaxValue &&
                                pred.Scores is { Length: > 0 } validScores && validScores.All(float.IsFinite) &&
                                await _context.MaLois.AnyAsync(l => l.MaLoiID == (int)pred.PredictedMaLoi && l.Status))
                            {
                                lsChanDoan.MaMoHinh = await _context.MLModelInfos.Where(m => m.DangSuDung && m.LoaiBaiToan == "CHAN_DOAN_TRIEU_CHUNG_MA_LOI").OrderByDescending(m => m.NgayTao).Select(m => (int?)m.MaMoHinh).FirstOrDefaultAsync();
                                lsChanDoan.MaLoiAITop1 = (int)pred.PredictedMaLoi;
                                lsChanDoan.DoTinCayTop1 = validScores.Max();
                            }
                        }
                    }
                    catch (Exception ex) when (ex is not OperationCanceledException)
                    {
                        HttpContext.RequestServices.GetRequiredService<ILogger<TroLyChanDoanController>>()
                            .LogWarning(ex, "Không ghi được dự đoán ML.NET khi chốt phiếu {MaPhieu}.", MaPhieu);
                    }
                }

                _context.LichSuChanDoans.Add(lsChanDoan);
                await _context.SaveChangesAsync(); // Sinh Id cho lsChanDoan

                if (TrieuChungIds != null && TrieuChungNames != null && TrieuChungIds.Length == TrieuChungNames.Length)
                {
                    for (int i = 0; i < TrieuChungIds.Length; i++)
                    {
                        _context.LichSuChanDoanTrieuChungs.Add(new LichSuChanDoanTrieuChung
                        {
                            MaLichSuChanDoan = lsChanDoan.MaLichSuChanDoan,
                            MaTrieuChung = TrieuChungIds[i],
                            TenTrieuChungLuuTru = TrieuChungNames[i]
                        });
                    }
                    await _context.SaveChangesAsync();
                }

                await transaction.CommitAsync();
                var daGo = string.Join(", ", tenLoiGo);
                TempData["Success"] = Services.UiLanguage.Text(Request,
                    $"Đã chốt đơn sửa chữa cho Phiếu #HD-{MaPhieu:D4} thành công!" + (daGo == "" ? "" : $" Đã gỡ lỗi: {daGo}."),
                    $"Diagnosis confirmed for ticket #HD-{MaPhieu:D4}." + (daGo == "" ? "" : $" Removed: {daGo}."));
            }

            return RedirectToAction("Details", "PhieuTiepNhan", new { id = MaPhieu });
        }

        [HttpPost]
        [Authorize(Roles = "Admin KTV")]
        [ValidateAntiForgeryToken]
        public Task<IActionResult> HuanLuyen([FromServices] System.Threading.Channels.Channel<Services.AITrainingRequest> channel)
        {
            return Task.FromResult<IActionResult>(StatusCode(409,"Huấn luyện trực tiếp trên website đang bị khóa; cần quy trình offline được cấp quyền riêng."));
        }
    }
}
