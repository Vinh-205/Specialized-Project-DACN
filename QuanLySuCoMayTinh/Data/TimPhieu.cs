using System.Text.RegularExpressions;
using QuanLySuCoMayTinh.Models;

namespace QuanLySuCoMayTinh.Data
{
    /// <summary>Cách tìm phiếu dùng chung cho ô tìm trên cùng, danh sách phiếu và xuất CSV.</summary>
    public static class TimPhieu
    {
        /// <summary>Đọc mã phiếu từ các cách viết 64, 0064, HD-0064, #HD-0064; trả về null khi từ khóa không phải mã.</summary>
        private static int? DocMa(string tuKhoa) =>
            Regex.Match(tuKhoa, @"^#?\s*(?:HD)?\s*-?\s*([0-9]{1,9})$", RegexOptions.IgnoreCase) is { Success: true } m
                ? int.Parse(m.Groups[1].Value) : null;

        /// <summary>Bộ lọc của màn hình danh sách và tệp CSV: từ khóa kèm trạng thái.</summary>
        public static IQueryable<PhieuTiepNhan> LocDanhSach(this IQueryable<PhieuTiepNhan> phieu, string? tuKhoa, string? trangThai) =>
            (string.IsNullOrEmpty(trangThai) || trangThai == "Tất cả trạng thái" ? phieu : phieu.Where(p => p.TrangThai == trangThai)).TheoTuKhoa(tuKhoa);

        /// <summary>Lọc theo mã phiếu, số điện thoại, tên khách, tên máy hoặc tên lỗi; phiếu trùng đúng mã đứng đầu, còn lại mới nhất trước.</summary>
        public static IOrderedQueryable<PhieuTiepNhan> TheoTuKhoa(this IQueryable<PhieuTiepNhan> phieu, string? tuKhoa)
        {
            var tu = tuKhoa?.Trim() ?? "";
            if (tu.Length == 0) return phieu.OrderByDescending(p => p.NgayNhan);

            var ma = DocMa(tu);
            // Gõ số trần thì vẫn khớp một phần mã như trước; gõ có HD thì chỉ khớp đúng mã.
            var phanMa = Regex.IsMatch(tu, "^[1-9][0-9]*$") ? tu : null;

            // Số điện thoại lưu dạng 0... hoặc +84..., người dùng có thể gõ kèm dấu cách, chấm, gạch.
            string? sdt = null, sdtKhac = null;
            if (Regex.IsMatch(tu, @"^[0-9\s.\-+()]+$"))
            {
                var so = Regex.Replace(tu, @"[^0-9+]", "");
                if (so.Length >= 4)
                {
                    sdt = so;
                    sdtKhac = Regex.IsMatch(so, @"^\+?84[0-9]{8,}$") ? "0" + so[(so.IndexOf("84", StringComparison.Ordinal) + 2)..]
                        : so.StartsWith('0') ? "+84" + so[1..] : so;
                }
            }

            return phieu.Where(p =>
                    p.MaPhieu == ma ||
                    (phanMa != null && p.MaPhieu.ToString().Contains(phanMa)) ||
                    (sdt != null && (p.SoDienThoai.Contains(sdt) || p.SoDienThoai.Contains(sdtKhac!))) ||
                    p.KhachHang!.HoTen.Contains(tu) ||
                    p.ThietBi!.TenTB.Contains(tu) ||
                    p.ChiTietLois.Any(c => c.MaLoiNavigation.TenLoi.Contains(tu)))
                .OrderByDescending(p => p.MaPhieu == ma).ThenByDescending(p => p.NgayNhan);
        }
    }
}
