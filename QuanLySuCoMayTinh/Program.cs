using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using QuanLySuCoMayTinh.Data;
using System.Threading.Channels;
using QuanLySuCoMayTinh.Services;
using Microsoft.Extensions.ML;
using QuanLySuCoMayTinh.Models.ML;

var builder = WebApplication.CreateBuilder(args);

// Khởi tạo file model rỗng nếu chưa có để tránh lỗi khi startup
var modelsDir = QuanLySuCoMayTinh.Services.ModelPaths.Root(builder.Configuration, builder.Environment.ContentRootPath);
if (!Directory.Exists(modelsDir)) Directory.CreateDirectory(modelsDir);
var activeModelPath = Path.Combine(modelsDir, "ActiveModel.zip");
if (!File.Exists(activeModelPath))
{
    // Tạo file zip rỗng tạm (có thể không chạy được Predict nhưng tránh crash startup)
    // Cách an toàn hơn: Chỉ AddPredictionEnginePool nếu file tồn tại
}

builder.Services.AddPredictionEnginePool<ChanDoanData, ChanDoanPrediction>()
    .FromFile(modelName: "DiagnosticModel", filePath: activeModelPath, watchForChanges: true);

// --- ĐOẠN CODE KẾT NỐI DATABASE MÌNH THÊM VÀO ĐÂY NÈ ---
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));
// -------------------------------------------------------

// Add services to the container.
builder.Services.AddControllersWithViews();

// Cấu hình Cookie Authentication cho toàn bộ hệ thống
builder.Services.AddAuthentication(Microsoft.AspNetCore.Authentication.Cookies.CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options => {
        options.LoginPath = "/Auth/Login";
        options.LogoutPath = "/Auth/Logout";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        // Môi trường phát triển còn dùng http; bản triển khai chỉ gửi cookie qua HTTPS.
        options.Cookie.SecurePolicy = builder.Environment.IsDevelopment() ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
        // Tài khoản bị khóa, bị xóa hoặc đổi vai trò thì phiên cũ hết hiệu lực ngay.
        options.Events.OnValidatePrincipal = async ctx =>
        {
            var db = ctx.HttpContext.RequestServices.GetRequiredService<ApplicationDbContext>();
            var hopLe = int.TryParse(ctx.Principal?.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
                && ctx.Principal!.FindFirstValue(ClaimTypes.Role) is { } vaiTro
                && await db.Users.AnyAsync(u => u.USERID == id && u.Status && u.Role == vaiTro);
            if (hopLe) return;
            ctx.RejectPrincipal();
            await ctx.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        };
    });

// Mô hình song ngữ (ONNX Runtime, chạy trong website). Thiếu tệp thì SanSang=false và hệ thống dùng luật từ khóa.
builder.Services.AddSingleton(sp =>
{
    var cfg = sp.GetRequiredService<IConfiguration>();
    var dir = QuanLySuCoMayTinh.Services.ModelPaths.SongNgu(cfg, Directory.GetCurrentDirectory());
    return new QuanLySuCoMayTinh.Services.SongNguClassifier(dir, cfg["AI:SongNguModel"] ?? "song_ngu_int8.onnx");
});
builder.Services.AddSingleton<MaTaiAnh>();
builder.Services.AddSingleton<QuanLySuCoMayTinh.Services.TrieuChungMatcher>();
builder.Services.AddSingleton(sp =>
{
    var cfg = sp.GetRequiredService<IConfiguration>();
    return new QuanLySuCoMayTinh.Services.MaLoiTrucTiepClassifier(sp.GetRequiredService<QuanLySuCoMayTinh.Services.SongNguClassifier>(),
        Path.Combine(QuanLySuCoMayTinh.Services.ModelPaths.Root(cfg, Directory.GetCurrentDirectory()), "MaLoiTrucTiep"));
});
builder.Services.AddSingleton(sp =>
{
    var cfg = sp.GetRequiredService<IConfiguration>();
    return new QuanLySuCoMayTinh.Services.KetQuaSuaClassifier(sp.GetRequiredService<QuanLySuCoMayTinh.Services.SongNguClassifier>(),
        Path.Combine(QuanLySuCoMayTinh.Services.ModelPaths.Root(cfg, Directory.GetCurrentDirectory()), "KetQuaSua"));
});
builder.Services.AddSingleton<QuanLySuCoMayTinh.Services.ChanDoanAIService>();
builder.Services.AddSingleton(Channel.CreateUnbounded<AITrainingRequest>());
// No automatic training service in the ERD V4 runtime.

builder.ThemBaoMat();

var app = builder.Build();

// Schema changes and fixture initialization are explicit maintenance operations only.
// Bảo trì một lần: dotnet run -- --bam-mat-khau (băm các mật khẩu cũ còn lưu dạng văn bản thường rồi thoát).
if (args.Contains("--bam-mat-khau"))
{
    using var scope = app.Services.CreateScope();
    var soTaiKhoan = await MatKhau.BamTatCaAsync(scope.ServiceProvider.GetRequiredService<ApplicationDbContext>());
    Console.WriteLine($"Đã băm mật khẩu của {soTaiKhoan} tài khoản.");
    return;
}

// Configure the HTTP request pipeline.
app.DungHeaderBaoMat();
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
}

app.UseStatusCodePagesWithReExecute("/Home/TrangThai", "?ma={0}");
// Mô hình robot .glb chưa có trong bảng loại file mặc định nên phải khai báo, nếu không sẽ trả 404.
var loaiFile = new Microsoft.AspNetCore.StaticFiles.FileExtensionContentTypeProvider();
loaiFile.Mappings[".glb"] = "model/gltf-binary";
app.UseStaticFiles(new StaticFileOptions { ContentTypeProvider = loaiFile }); // Đảm bảo phục vụ file tĩnh đúng cách trên IIS Somee
app.UseRouting();

app.UseAuthentication(); // Bắt buộc phải đặt ngay TRƯỚC UseAuthorization
app.UseAuthorization();
app.UseRateLimiter(); // Sau xác thực để giới hạn gọi AI theo từng tài khoản

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Welcome}/{id?}");
// Địa chỉ chỉ có tên controller, ví dụ /PhieuTiepNhan, mở trang Index.
app.MapControllerRoute(
    name: "danh-sach",
    pattern: "{controller}/{action=Index}/{id?}");

// Nạp sẵn mô hình AI sau khi web đã mở cổng, để lượt chẩn đoán đầu tiên không phải chờ.
app.Lifetime.ApplicationStarted.Register(() => Task.Run(() =>
{
    try { app.Services.GetRequiredService<QuanLySuCoMayTinh.Services.SongNguClassifier>().Predict("máy không lên nguồn"); }
    catch (Exception ex) { app.Logger.LogWarning(ex, "Không nạp sẵn được mô hình AI"); }
}));

app.Run();