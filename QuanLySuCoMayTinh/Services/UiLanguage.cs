namespace QuanLySuCoMayTinh.Services;

public static class UiLanguage
{
    public static string Text(HttpRequest request, string vietnamese, string english) =>
        request.Cookies["HelpdeskLanguage"] == "en" ? english : vietnamese;

    public static string CatalogEnglish(string? text) => text switch
    {
        "1. Ghi lại cấu hình khởi động hiện tại. 2. Kiểm tra ổ hệ thống có được firmware nhận không. 3. Dùng menu khởi động một lần để thử Windows Boot Manager của đúng ổ. 4. Nếu thử thành công, đặt mục đó lên đầu và kiểm tra lại sau khi khởi động. Nếu mục này bị thiếu, ghi nhận để kiểm tra phân vùng EFI; tránh định dạng ổ hoặc thay đổi chế độ lưu trữ trong bước kiểm tra ban đầu." => "1. Record the current boot configuration. 2. Check whether the firmware detects the system drive. 3. Use the one-time boot menu to try Windows Boot Manager for the correct drive. 4. If it boots, move that entry to the top and restart to verify. If the entry is missing, note that the EFI partition needs checking. Avoid formatting the drive or changing storage mode during the initial inspection.",
        "Ổ hệ thống xuất hiện trong firmware, nhưng thứ tự khởi động ưu tiên mục hoặc ổ khác." => "The firmware detects the system drive, but the boot order prioritizes another entry or drive.",
        "Đã thử bộ sạc khác, đầu cắm chắc chắn nhưng pin vẫn không nạp" => "The battery still does not charge with a different charger and a secure connection.",
        _ => text ?? ""
    };
    public static string PartCategoryEnglish(string? category) => category switch
    {
        "Bàn phím" => "Keyboard",
        "Card Mạng" => "Network adapter",
        "Vật tư khác" => "Other supplies",
        "Màn hình" => "Display",
        "Nguồn" => "Power supply",
        "Pin" => "Battery",
        "Quạt" => "Fan",
        _ => category ?? ""
    };
}
