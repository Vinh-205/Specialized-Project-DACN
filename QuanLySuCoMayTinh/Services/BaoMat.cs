using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.HttpOverrides;

namespace QuanLySuCoMayTinh.Services
{
    /// <summary>Giới hạn tần suất, header bảo mật và cấu hình chạy sau proxy HTTPS.</summary>
    public static class BaoMat
    {
        public const string DangNhap = "dang-nhap", GoiAI = "goi-ai", CongKhai = "cong-khai", TraCuu = "tra-cuu";

        public static void ThemBaoMat(this WebApplicationBuilder builder)
        {
            var cfg = builder.Configuration.GetSection("BaoMat");
            builder.Services.AddRateLimiter(o =>
            {
                o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
                o.OnRejected = async (ctx, huy) =>
                {
                    ctx.HttpContext.Response.Headers.RetryAfter = "60";
                    // Trang gửi bằng fetch cần JSON; biểu mẫu thường nhận trang thông báo 429.
                    if (ctx.HttpContext.Request.Headers.Accept.ToString().Contains("application/json"))
                        await ctx.HttpContext.Response.WriteAsJsonAsync(new { success = false, message = "Bạn thao tác quá nhanh. Hãy đợi một phút rồi thử lại." }, huy);
                };
                o.AddPolicy(DangNhap, c => MoiPhut(DiaChi(c), cfg.GetValue("DangNhapMoiPhut", 10)));
                o.AddPolicy(CongKhai, c => MoiPhut(DiaChi(c), cfg.GetValue("CongKhaiMoiPhut", 20)));
                o.AddPolicy(GoiAI, c => MoiPhut(c.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? DiaChi(c), cfg.GetValue("GoiAIMoiPhut", 60)));
                o.AddPolicy(TraCuu, c => MoiPhut(c.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? DiaChi(c), cfg.GetValue("TraCuuMoiPhut", 30)));
            });

            // Render đặt sẵn biến RENDER. Chỉ tin X-Forwarded-* khi biết chắc có proxy đứng trước.
            if (cfg.GetValue("SauProxy", Environment.GetEnvironmentVariable("RENDER") != null))
                builder.Services.Configure<ForwardedHeadersOptions>(o =>
                {
                    o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
                    o.KnownNetworks.Clear();
                    o.KnownProxies.Clear();
                });
        }

        public static void DungHeaderBaoMat(this WebApplication app)
        {
            app.UseForwardedHeaders();
            if (!app.Environment.IsDevelopment()) app.UseHsts();
            app.UseHttpsRedirection();
            app.Use((ctx, next) =>
            {
                var h = ctx.Response.Headers;
                h.XContentTypeOptions = "nosniff";
                h.XFrameOptions = "SAMEORIGIN";
                h["Referrer-Policy"] = "strict-origin-when-cross-origin";
                h.ContentSecurityPolicy = "frame-ancestors 'self'; object-src 'none'; base-uri 'self'; form-action 'self'";
                return next();
            });
        }

        private static string DiaChi(HttpContext c) => c.Connection.RemoteIpAddress?.ToString() ?? "khong-ro";

        private static RateLimitPartition<string> MoiPhut(string khoa, int soLan) =>
            RateLimitPartition.GetFixedWindowLimiter(khoa, _ => new FixedWindowRateLimiterOptions { PermitLimit = soLan, Window = TimeSpan.FromMinutes(1) });
    }
}
