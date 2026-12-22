using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuanLySuCoMayTinh.Data;
using QuanLySuCoMayTinh.Models;
using QuanLySuCoMayTinh.Models.ML;
using System.Security.Claims;
using System.Text.Json;
namespace QuanLySuCoMayTinh.Controllers;
public partial class ChiTietSuaChuaController
{
    [HttpPost,ValidateAntiForgeryToken,Authorize(Roles="Admin KTV,KTV")]
    public async Task<IActionResult> CapNhatKiemTraLai(int maCT,string trangThai,string? bangChung)
    {
        if (trangThai is not ("Đạt" or "Không đạt") || string.IsNullOrWhiteSpace(bangChung) || bangChung.Length>1000) return this.TrangLoi(400,"Cần kết quả và tham chiếu bằng chứng kiểm tra lại.","A result and evidence reference are required.");
        var ct=await _context.ChiTietSuaChuas.Include(x=>x.PhieuTiepNhan).FirstOrDefaultAsync(x=>x.MaCT==maCT);
        if(ct==null)return NotFound();
        if(!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier),out var actor))return Forbid();
        if(!User.IsInRole("Admin KTV")&&ct.PhieuTiepNhan?.MaUser_KTV!=actor)return Forbid();
        await using var tx=await _context.Database.BeginTransactionAsync();
        await _context.KhoaPhieuAsync(ct.MaPhieu); // tuần tự hóa với xác minh và hoàn kho trên cùng phiếu
        ct.TrangThaiKiemTraLai=trangThai;ct.ThamChieuBangChungKiemTraLai=bangChung.Trim();ct.ThoiGianKiemTraLai=DateTime.Now;
        var histories=await _context.LichSuChanDoans.Where(x=>x.MaPhieu==ct.MaPhieu&&x.TrangThaiXacMinh=="Đã xác minh").ToListAsync();
        foreach(var h in histories) h.HuyXacMinh();
        await _context.SaveChangesAsync();await tx.CommitAsync();
        return RedirectToAction("Details","PhieuTiepNhan",new{id=ct.MaPhieu});
    }
}
public partial class TroLyChanDoanController
{
    [HttpPost,ValidateAntiForgeryToken,Authorize(Roles="Admin KTV,KTV")]
    public async Task<IActionResult> XacMinhNguyenNhan(int maLichSuChanDoan,int maLoiThucTe)
    {
        var h=await _context.LichSuChanDoans.Include(x=>x.PhieuTiepNhan).FirstOrDefaultAsync(x=>x.MaLichSuChanDoan==maLichSuChanDoan);
        if(h==null)return NotFound();
        if(!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier),out var actor))return Forbid();
        if(!User.IsInRole("Admin KTV")&&h.PhieuTiepNhan?.MaUser_KTV!=actor)return Forbid();
        if(!await _context.Users.AnyAsync(x=>x.USERID==actor&&x.Status))return Forbid();
        if(!await _context.MaLois.AnyAsync(x=>x.MaLoiID==maLoiThucTe&&x.Status))return this.TrangLoi(400,"Lỗi này không có hoặc đã ngừng dùng trong danh mục.","This fault is missing from the catalog or no longer in use.");
        await using var tx=await _context.Database.BeginTransactionAsync();
        await _context.KhoaPhieuAsync(h.MaPhieu);
        if(!await _context.ChiTietLois.AnyAsync(x=>x.MaPhieu==h.MaPhieu&&x.MaLoi==maLoiThucTe))return this.TrangLoi(400,"Nguyên nhân phải thuộc lỗi KTV đã chọn trên phiếu.","The cause must be one of the faults on this ticket.");
        var checks=await _context.ChiTietSuaChuas.Where(x=>x.MaPhieu==h.MaPhieu).ToListAsync();
        if(h.LyDoChuaXacMinhDuoc(checks) is { } lyDo)return this.TrangLoi(400,lyDo.Vi,lyDo.En);
        h.MaLoiThucTe=maLoiThucTe;h.TrangThaiXacMinh="Đã xác minh";h.NgayXacMinh=DateTime.Now;h.MaNguoiDungXacMinh=actor;h.NguonDuLieu=TrainingDataSource.RealRepair;
        h.TenLoiThucTeLuuTru=await _context.MaLois.Where(x=>x.MaLoiID==maLoiThucTe).Select(x=>x.TenLoi).SingleAsync();
        
        await _context.SaveChangesAsync();await tx.CommitAsync();return RedirectToAction("Details","PhieuTiepNhan",new{id=h.MaPhieu});
    }
}
