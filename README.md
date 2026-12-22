# Quản lý chẩn đoán và giải pháp sự cố máy tính

Đồ án chuyên ngành, HUTECH. Website IT Helpdesk giúp cửa hàng sửa chữa tiếp nhận máy, chẩn đoán lỗi, xuất linh kiện, chốt phí và nhận đánh giá của khách.

Công nghệ: ASP.NET Core 8 MVC, Entity Framework Core, SQL Server, ONNX Runtime và ML.NET. Mô hình AI chạy ngay trong website, không gọi dịch vụ ngoài.

## Cấu trúc

```
├── QuanLySuCoMayTinh/        Website
│   ├── Controllers/ Models/ Views/ Services/ Data/
│   ├── Migrations/           Lịch sử lược đồ của EF Core
│   ├── Database/             Script SQL bổ sung danh mục
│   │   └── LuocDo/           Script lược đồ từ PowerDesigner (tham khảo)
│   ├── Client/ scripts/      Mã nguồn biểu tượng, linh vật và script kiểm thử
│   ├── Tools/                Công cụ dựng mô hình laptop 3D
│   ├── wwwroot/              CSS, JavaScript, hình ảnh
│   └── DESIGN.md             Quy chuẩn giao diện
├── AI-Models/                Mô hình AI đang dùng (tệp ONNX lưu bằng Git LFS)
└── KiemThu-HTTP/             Kịch bản kiểm thử luồng nghiệp vụ
```

## Cài đặt

1. Chạy `git lfs install` trước khi clone, vì mô hình ONNX nặng khoảng 113 MB.
2. `git clone https://github.com/Vinh-205/Specialized-Project-DACN.git`
3. Trong `QuanLySuCoMayTinh/`, chép `appsettings.example.json` thành `appsettings.json` và `appsettings.Development.example.json` thành `appsettings.Development.json`, rồi điền chuỗi kết nối. Hai tệp này đã được loại khỏi Git.
4. `dotnet ef database update`
5. `dotnet run -- --bam-mat-khau` để băm mật khẩu của các tài khoản mẫu.
6. `dotnet run`, mở `http://localhost:5294`, đăng nhập và **đổi ngay mật khẩu mặc định** trước khi cho người khác truy cập.

`AI:ModelRoot` trong tệp mẫu trỏ tới `../AI-Models`. Khi triển khai, đặt biến môi trường `AI__ModelRoot` thành đường dẫn tuyệt đối.

## Mô hình AI

| Thư mục | Nội dung |
|---|---|
| `SongNgu` | Bộ mã hóa song ngữ ONNX: phân loại yêu cầu, mức ưu tiên, nhóm lỗi |
| `MaLoiTrucTiep` | Dự đoán trực tiếp mã lỗi và ước lượng độ tin cậy |
| `KetQuaSua` | Dự đoán khả năng sửa được |

AI chỉ gợi ý, kỹ thuật viên là người chốt mã lỗi và giải pháp. Nhãn mã lỗi dùng để huấn luyện là nhãn yếu, chưa có ca sửa thật được xác minh. Xem thêm `AI-Models/README.md`.

## Kiểm thử

Chạy trong `QuanLySuCoMayTinh/`:

```
dotnet build
node scripts/test-diagnosis-filter.cjs
node scripts/test-diagnosis-solutions.cjs
```

Sao lưu cơ sở dữ liệu và thử khôi phục: `pwsh scripts/sao-luu-csdl.ps1`.

Nhạc nền của trang chào mừng nằm ở `QuanLySuCoMayTinh/wwwroot/audio/` (AAC, khoảng 29 MB) và đi kèm mọi cách triển khai. Muốn đổi nhạc thì thay tệp này và sửa `data-track` trong `Views/Home/Welcome.cshtml`; người xem cũng có thể chọn tệp nhạc riêng ngay trên trang.
