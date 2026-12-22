using Microsoft.AspNetCore.DataProtection;

namespace QuanLySuCoMayTinh.Services
{
    /// <summary>Mã ký có hạn 30 phút gắn với một phiếu, cho phép điện thoại tải ảnh qua QR mà không cần đăng nhập.</summary>
    public class MaTaiAnh(IDataProtectionProvider provider)
    {
        private readonly ITimeLimitedDataProtector _protector = provider.CreateProtector("TaiAnhQuaQR").ToTimeLimitedDataProtector();

        public string Tao(int maPhieu) => _protector.Protect(maPhieu.ToString(), TimeSpan.FromMinutes(30));

        public bool HopLe(string? ma, int maPhieu)
        {
            if (string.IsNullOrEmpty(ma)) return false;
            try { return _protector.Unprotect(ma) == maPhieu.ToString(); }
            catch (System.Security.Cryptography.CryptographicException) { return false; }
        }
    }
}
