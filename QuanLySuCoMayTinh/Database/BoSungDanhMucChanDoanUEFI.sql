SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @TenLoi nvarchar(150) = N'Firmware chọn sai mục khởi động UEFI';
DECLARE @TenTrieuChung nvarchar(150) = N'Firmware nhận ổ nhưng chọn sai mục khởi động';
DECLARE @HuongDan nvarchar(max) = N'1. Ghi lại cấu hình khởi động hiện tại. 2. Kiểm tra ổ hệ thống có được firmware nhận không. 3. Dùng menu khởi động một lần để thử Windows Boot Manager của đúng ổ. 4. Nếu thử thành công, đặt mục đó lên đầu và kiểm tra lại sau khi khởi động. Nếu mục này bị thiếu, ghi nhận để kiểm tra phân vùng EFI; tránh định dạng ổ hoặc thay đổi chế độ lưu trữ trong bước kiểm tra ban đầu.';
DECLARE @MaLoi int, @MaTrieuChung int;

SELECT @MaLoi = MaLoi FROM dbo.MA_LOI WITH (UPDLOCK, HOLDLOCK) WHERE TenLoi = @TenLoi;
IF @MaLoi IS NULL
BEGIN
    INSERT dbo.MA_LOI (TenLoi, PhanLoai, TrangThaiSuDung)
    VALUES (@TenLoi, N'Hệ điều hành', 1);
    SET @MaLoi = CONVERT(int, SCOPE_IDENTITY());
END;

SELECT @MaTrieuChung = MaTrieuChung FROM dbo.TRIEU_CHUNG WITH (UPDLOCK, HOLDLOCK) WHERE TenTrieuChung = @TenTrieuChung;
IF @MaTrieuChung IS NULL
BEGIN
    INSERT dbo.TRIEU_CHUNG (TenTrieuChung, MoTa)
    VALUES (@TenTrieuChung, N'Ổ hệ thống xuất hiện trong firmware, nhưng thứ tự khởi động ưu tiên mục hoặc ổ khác.');
    SET @MaTrieuChung = CONVERT(int, SCOPE_IDENTITY());
END;

IF NOT EXISTS (SELECT 1 FROM dbo.TRIEU_CHUNG_LOI WITH (UPDLOCK, HOLDLOCK) WHERE MaLoi = @MaLoi AND MaTrieuChung = @MaTrieuChung)
    INSERT dbo.TRIEU_CHUNG_LOI (MaLoi, MaTrieuChung) VALUES (@MaLoi, @MaTrieuChung);

IF NOT EXISTS (SELECT 1 FROM dbo.GIAI_PHAP WITH (UPDLOCK, HOLDLOCK) WHERE NoiDungTungBuoc = @HuongDan)
    INSERT dbo.GIAI_PHAP (NoiDungTungBuoc, MucDoKho, TrangThaiSuDung) VALUES (@HuongDan, 2, 1);

COMMIT;
SELECT @MaLoi AS MaLoi, @MaTrieuChung AS MaTrieuChung;
