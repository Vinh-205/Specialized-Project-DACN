using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using QuanLySuCoMayTinh.Data;
using QuanLySuCoMayTinh.Models;

namespace QuanLySuCoMayTinh.Services
{
    /// <summary>Băm và kiểm tra mật khẩu bằng PasswordHasher của ASP.NET Core (PBKDF2, muối ngẫu nhiên).</summary>
    public static class MatKhau
    {
        // 210.000 vòng PBKDF2-HMAC-SHA512; bản băm có số vòng thấp hơn được băm lại ở lần đăng nhập kế tiếp.
        private static readonly PasswordHasher<User> _hasher = new(Microsoft.Extensions.Options.Options.Create(
            new PasswordHasherOptions { IterationCount = 210_000 }));

        private static readonly HashSet<string> _quaPhoBien = new(StringComparer.OrdinalIgnoreCase)
        { "12345678", "123456789", "1234567890", "password", "password1", "matkhau123", "qwertyui", "qwerty123", "11111111", "00000000", "admin123", "admin1234", "abc12345", "abcd1234", "iloveyou" };

        /// <summary>Trả về câu báo lỗi khi mật khẩu mới quá yếu, hoặc null khi dùng được.</summary>
        public static string? LoiMatKhau(string? matKhau, string tenDangNhap)
        {
            if (string.IsNullOrWhiteSpace(matKhau) || matKhau.Length < 8) return "Mật khẩu phải có ít nhất 8 ký tự.";
            if (matKhau.Length > 128) return "Mật khẩu tối đa 128 ký tự.";
            if (_quaPhoBien.Contains(matKhau) || string.Equals(matKhau, tenDangNhap, StringComparison.OrdinalIgnoreCase))
                return "Mật khẩu này quá dễ đoán. Hãy chọn mật khẩu khác.";
            return null;
        }

        public static string Bam(User user, string matKhau) => _hasher.HashPassword(user, matKhau);

        /// <summary>
        /// Bản ghi cũ lưu văn bản thường vẫn đăng nhập được một lần; <paramref name="canBamLai"/> báo cho nơi gọi lưu lại dạng băm.
        /// </summary>
        public static bool KiemTra(User user, string? matKhau, out bool canBamLai)
        {
            canBamLai = false;
            if (string.IsNullOrEmpty(matKhau) || string.IsNullOrEmpty(user.Password_Hash)) return false;
            if (!DaBam(user.Password_Hash))
            {
                canBamLai = CryptographicOperations.FixedTimeEquals(
                    Encoding.UTF8.GetBytes(user.Password_Hash), Encoding.UTF8.GetBytes(matKhau));
                return canBamLai;
            }
            var kq = _hasher.VerifyHashedPassword(user, user.Password_Hash, matKhau);
            canBamLai = kq == PasswordVerificationResult.SuccessRehashNeeded;
            return kq != PasswordVerificationResult.Failed;
        }

        /// <summary>Định dạng V3 của Identity: base64 của 61 byte, byte đầu là 0x01.</summary>
        public static bool DaBam(string giaTri)
        {
            Span<byte> b = stackalloc byte[64];
            return giaTri.Length == 84 && Convert.TryFromBase64String(giaTri, b, out var n) && n == 61 && b[0] == 1;
        }

        /// <summary>Lệnh bảo trì chạy một lần: băm mọi mật khẩu còn lưu dạng văn bản thường.</summary>
        public static async Task<int> BamTatCaAsync(ApplicationDbContext context)
        {
            var canBam = (await context.Users.ToListAsync()).Where(u => !DaBam(u.Password_Hash)).ToList();
            foreach (var u in canBam) u.Password_Hash = Bam(u, u.Password_Hash);
            await context.SaveChangesAsync();
            return canBam.Count;
        }
    }
}
