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

        /// <summary>
        /// R27: hủy các xác minh của phiếu khi không còn hạng mục Đạt có bằng chứng ghi sau lần chẩn đoán đó.
        /// Gọi sau khi đã lưu việc xóa hạng mục, trong cùng giao dịch đang khóa phiếu.
        /// </summary>
        public static async Task HuyXacMinhMatCanCuAsync(this ApplicationDbContext context, int maPhieu)
        {
            var conLai = await context.ChiTietSuaChuas.Where(x => x.MaPhieu == maPhieu).ToListAsync();
            foreach (var h in await context.LichSuChanDoans.Where(x => x.MaPhieu == maPhieu && x.TrangThaiXacMinh == "Đã xác minh").ToListAsync())
                if (!conLai.Any(h.CoCanCu))
                    h.HuyXacMinh();
            await context.SaveChangesAsync();
        }
    }
}
