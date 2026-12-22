using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace QuanLySuCoMayTinh.Migrations
{
    /// <inheritdoc />
    public partial class AlignErdV4 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
IF SESSION_CONTEXT(N'ERDV4ArchiveHash') IS NULL THROW 51000, 'Verified external archive required', 1;
IF EXISTS(SELECT 1 FROM PHIEU_TIEP_NHAN p WHERE p.MaLoi IS NOT NULL AND (SELECT COUNT(*) FROM GIAI_PHAP g WHERE g.MaLoi=p.MaLoi)<>1) THROW 51001, 'Ambiguous historical solution; stop', 1;
SELECT p.MaPhieu,k.SoDienThoai INTO #ErdV4Customer FROM PHIEU_TIEP_NHAN p JOIN THIET_BI t ON t.MaThietBi=p.MaThietBi JOIN KHACH_HANG k ON k.MaKhachHang=t.MaKhachHang;
IF (SELECT COUNT(*) FROM #ErdV4Customer)<>(SELECT COUNT(*) FROM PHIEU_TIEP_NHAN) THROW 51002, 'Missing customer lineage', 1;
SELECT p.MaPhieu,p.MaLoi,g.MaGiaiPhap INTO #ErdV4Fault FROM PHIEU_TIEP_NHAN p JOIN GIAI_PHAP g ON g.MaLoi=p.MaLoi;
");
            migrationBuilder.DropForeignKey(
                name: "FK_CHI_TIET_SUA_CHUA_PHIEU_TIEP_NHAN_MaPhieu",
                table: "CHI_TIET_SUA_CHUA");

            migrationBuilder.DropForeignKey(
                name: "FK_GIAI_PHAP_MA_LOI_MaLoi",
                table: "GIAI_PHAP");

            migrationBuilder.DropForeignKey(
                name: "FK_PHIEU_TIEP_NHAN_MA_LOI_MaLoi",
                table: "PHIEU_TIEP_NHAN");

            migrationBuilder.DropForeignKey(
                name: "FK_SU_DUNG_LINH_KIEN_CHI_TIET_SUA_CHUA_MaChiTietSuaChua",
                table: "SU_DUNG_LINH_KIEN");

            migrationBuilder.DropForeignKey(
                name: "FK_SU_DUNG_LINH_KIEN_LINH_KIEN_MaLinhKien",
                table: "SU_DUNG_LINH_KIEN");

            migrationBuilder.DropForeignKey(
                name: "FK_THIET_BI_KHACH_HANG_MaKhachHang",
                table: "THIET_BI");

            migrationBuilder.DropTable(
                name: "LICH_SU_TRANG_THAI");

            migrationBuilder.DropIndex(
                name: "IX_THIET_BI_MaKhachHang",
                table: "THIET_BI");

            migrationBuilder.DropIndex(
                name: "IX_PHIEU_TIEP_NHAN_MaLoi",
                table: "PHIEU_TIEP_NHAN");

            migrationBuilder.DropPrimaryKey(
                name: "PK_KHACH_HANG",
                table: "KHACH_HANG");

            migrationBuilder.DropIndex(
                name: "IX_GIAI_PHAP_MaLoi",
                table: "GIAI_PHAP");

            migrationBuilder.DropPrimaryKey(
                name: "PK_SU_DUNG_LINH_KIEN",
                table: "SU_DUNG_LINH_KIEN");

            migrationBuilder.DropPrimaryKey(
                name: "PK_CHI_TIET_SUA_CHUA",
                table: "CHI_TIET_SUA_CHUA");





























































































            migrationBuilder.DropColumn(
                name: "MaKhachHang",
                table: "THIET_BI");

            migrationBuilder.DropColumn(
                name: "MaLoi",
                table: "PHIEU_TIEP_NHAN");

            migrationBuilder.DropColumn(
                name: "MaKhachHang",
                table: "KHACH_HANG");

            migrationBuilder.DropColumn(
                name: "MaLoi",
                table: "GIAI_PHAP");

            migrationBuilder.RenameTable(
                name: "SU_DUNG_LINH_KIEN",
                newName: "CT_SUA_CHUA");

            migrationBuilder.RenameTable(
                name: "CHI_TIET_SUA_CHUA",
                newName: "PHIEU_SUA_CHUA");

            migrationBuilder.RenameColumn(
                name: "MaChiTietSuaChua",
                table: "CT_SUA_CHUA",
                newName: "MaPhieuSuaChua");

            migrationBuilder.RenameIndex(
                name: "IX_SU_DUNG_LINH_KIEN_MaLinhKien",
                table: "CT_SUA_CHUA",
                newName: "IX_CT_SUA_CHUA_MaLinhKien");

            migrationBuilder.RenameColumn(
                name: "MaChiTietSuaChua",
                table: "PHIEU_SUA_CHUA",
                newName: "MaPhieuSuaChua");

            migrationBuilder.RenameIndex(
                name: "IX_CHI_TIET_SUA_CHUA_MaPhieu",
                table: "PHIEU_SUA_CHUA",
                newName: "IX_PHIEU_SUA_CHUA_MaPhieu");

            migrationBuilder.AddColumn<string>(
                name: "SoDienThoai",
                table: "PHIEU_TIEP_NHAN",
                type: "nvarchar(15)",
                maxLength: 15,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "ChanDoan",
                table: "CT_SUA_CHUA",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "HinhThuc",
                table: "CT_SUA_CHUA",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddPrimaryKey(
                name: "PK_KHACH_HANG",
                table: "KHACH_HANG",
                column: "SoDienThoai");

            migrationBuilder.AddPrimaryKey(
                name: "PK_CT_SUA_CHUA",
                table: "CT_SUA_CHUA",
                columns: new[] { "MaPhieuSuaChua", "MaLinhKien" });

            migrationBuilder.AddPrimaryKey(
                name: "PK_PHIEU_SUA_CHUA",
                table: "PHIEU_SUA_CHUA",
                column: "MaPhieuSuaChua");

            migrationBuilder.CreateTable(
                name: "CT_LOI",
                columns: table => new
                {
                    MaPhieu = table.Column<int>(type: "int", nullable: false),
                    MaLoi = table.Column<int>(type: "int", nullable: false),
                    MaGiaiPhap = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CT_LOI", x => new { x.MaPhieu, x.MaLoi });
                    table.ForeignKey(
                        name: "FK_CT_LOI_GIAI_PHAP_MaGiaiPhap",
                        column: x => x.MaGiaiPhap,
                        principalTable: "GIAI_PHAP",
                        principalColumn: "MaGiaiPhap",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CT_LOI_MA_LOI_MaLoi",
                        column: x => x.MaLoi,
                        principalTable: "MA_LOI",
                        principalColumn: "MaLoi",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CT_LOI_PHIEU_TIEP_NHAN_MaPhieu",
                        column: x => x.MaPhieu,
                        principalTable: "PHIEU_TIEP_NHAN",
                        principalColumn: "MaPhieu",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PHIEU_TIEP_NHAN_SoDienThoai",
                table: "PHIEU_TIEP_NHAN",
                column: "SoDienThoai");

            migrationBuilder.CreateIndex(
                name: "IX_CT_LOI_MaGiaiPhap",
                table: "CT_LOI",
                column: "MaGiaiPhap");

            migrationBuilder.CreateIndex(
                name: "IX_CT_LOI_MaLoi",
                table: "CT_LOI",
                column: "MaLoi");

            migrationBuilder.Sql(@"
UPDATE p SET SoDienThoai=c.SoDienThoai FROM PHIEU_TIEP_NHAN p JOIN #ErdV4Customer c ON c.MaPhieu=p.MaPhieu;
INSERT INTO CT_LOI(MaPhieu,MaLoi,MaGiaiPhap) SELECT MaPhieu,MaLoi,MaGiaiPhap FROM #ErdV4Fault;
UPDATE CT_SUA_CHUA SET HinhThuc=N'Thay thế';
DROP TABLE #ErdV4Customer; DROP TABLE #ErdV4Fault;
DECLARE @drop nvarchar(max)=N'';
SELECT @drop=@drop+N'ALTER TABLE PHIEU_SUA_CHUA DROP CONSTRAINT '+QUOTENAME(d.name)+N';' FROM sys.default_constraints d JOIN sys.columns c ON c.object_id=d.parent_object_id AND c.column_id=d.parent_column_id WHERE d.parent_object_id=OBJECT_ID('PHIEU_SUA_CHUA') AND c.name IN('MaLK','SoLuong','DonGia','IsDeleted','ProcessingType');
EXEC sp_executesql @drop;
DROP INDEX IX_CHI_TIET_SUA_CHUA_MaLK ON PHIEU_SUA_CHUA;
ALTER TABLE PHIEU_SUA_CHUA DROP COLUMN MaLK,SoLuong,DonGia,IsDeleted,ProcessingType;
");
            migrationBuilder.AddForeignKey(
                name: "FK_CT_SUA_CHUA_LINH_KIEN_MaLinhKien",
                table: "CT_SUA_CHUA",
                column: "MaLinhKien",
                principalTable: "LINH_KIEN",
                principalColumn: "MaLinhKien",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_CT_SUA_CHUA_PHIEU_SUA_CHUA_MaPhieuSuaChua",
                table: "CT_SUA_CHUA",
                column: "MaPhieuSuaChua",
                principalTable: "PHIEU_SUA_CHUA",
                principalColumn: "MaPhieuSuaChua",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_PHIEU_SUA_CHUA_PHIEU_TIEP_NHAN_MaPhieu",
                table: "PHIEU_SUA_CHUA",
                column: "MaPhieu",
                principalTable: "PHIEU_TIEP_NHAN",
                principalColumn: "MaPhieu",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_PHIEU_TIEP_NHAN_KHACH_HANG_SoDienThoai",
                table: "PHIEU_TIEP_NHAN",
                column: "SoDienThoai",
                principalTable: "KHACH_HANG",
                principalColumn: "SoDienThoai",
                onDelete: ReferentialAction.Restrict);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            throw new InvalidOperationException("ERD V4 rollback requires the verified pre-migration backup and archive. Never reconstruct lost history with defaults.");
        }
    }
}
