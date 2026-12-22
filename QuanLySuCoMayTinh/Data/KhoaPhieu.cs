using Microsoft.EntityFrameworkCore;
using QuanLySuCoMayTinh.Models;

namespace QuanLySuCoMayTinh.Data
{
    public static class KhoaPhieu
    {
        /// <summary>
        /// Đọc phiếu và giữ khóa cập nhật tới hết giao dịch, để các yêu cầu đồng thời trên cùng phiếu chạy lần lượt.
        /// Phải gọi trong giao dịch và trước mọi lần nạp khác của phiếu trong cùng DbContext.
        /// </summary>
        public static Task<PhieuTiepNhan?> KhoaPhieuAsync(this ApplicationDbContext context, int maPhieu) =>
            context.PhieuTiepNhans
                .FromSql($"SELECT * FROM PHIEU_TIEP_NHAN WITH (UPDLOCK, HOLDLOCK) WHERE MaPhieu = {maPhieu}")
                .FirstOrDefaultAsync();
    }
}
