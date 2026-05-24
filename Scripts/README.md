# VietRental - Hệ thống cho thuê phương tiện giao thông

## Công nghệ sử dụng
- **Framework**: ASP.NET Core MVC 8.0
- **ORM**: Entity Framework Core 8.0
- **Database**: SQL Server (LocalDB / SQL Server Express)
- **Authentication**: Cookie Authentication
- **UI**: Bootstrap 5.3, Font Awesome 6.5, Google Fonts
- **IDE**: Visual Studio 2022 / VS Code

---

## Phân tích CSDL

### Các thực thể chính:
| Bảng | Mô tả |
|------|-------|
| `Roles` | Vai trò người dùng (Admin, Staff, Customer) |
| `Users` | Tài khoản người dùng |
| `VehicleTypes` | Loại phương tiện (xe máy, ô tô, xe tải...) |
| `Brands` | Hãng xe (Honda, Toyota, VinFast...) |
| `Vehicles` | Thông tin phương tiện cho thuê |
| `VehicleImages` | Ảnh phương tiện |
| `Promotions` | Mã khuyến mãi, giảm giá |
| `Bookings` | Đơn đặt thuê xe |
| `Payments` | Thông tin thanh toán |
| `Reviews` | Đánh giá phương tiện |
| `MaintenanceLogs` | Nhật ký bảo dưỡng |
| `Contacts` | Liên hệ từ khách hàng |

---

## Hướng dẫn cài đặt

### Bước 1: Yêu cầu hệ thống
- .NET 8.0 SDK
- SQL Server hoặc LocalDB
- Visual Studio 2022 (khuyến nghị)

### Bước 2: Khôi phục package
```bash
dotnet restore
```

### Bước 3: Tạo database
Chọn một trong hai cách:

**Cách A - Chạy SQL Script:**
```sql
-- Mở SQL Server Management Studio
-- Chạy file: Scripts/CreateDatabase.sql
```

**Cách B - EF Core Migrations:**
```bash
dotnet ef migrations add InitialCreate
dotnet ef database update
```

### Bước 4: Cấu hình connection string
M�� `appsettings.json`, chỉnh connection string theo môi trường:
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=(localdb)\\mssqllocaldb;Database=VehicleRentalDB;Trusted_Connection=True;TrustServerCertificate=true"
  }
}
```

### Bước 5: Chạy ứng dụng
```bash
dotnet run
```
Truy cập: `https://localhost:5001`

---

## Tài khoản demo

| Vai trò | Email | Mật khẩu |
|---------|-------|----------|
| Admin | admin@vehiclerental.vn | Admin@123 |
| Staff | staff@vehiclerental.vn | Admin@123 |
| Khách hàng | customer@gmail.com | Admin@123 |

---

## Cấu trúc dự án
```
VehicleRental/
├── Controllers/
│   ├── HomeController.cs       -- Trang chủ, giới thiệu, liên hệ
│   ├── VehicleController.cs    -- Danh sách, chi tiết xe
│   ├── BookingController.cs    -- Đặt xe, quản lý đơn
│   ├── AccountController.cs   -- Đăng nhập, đăng ký
│   └── AdminController.cs     -- Quản trị hệ thống
├── Models/
│   ├── Entities.cs            -- Các entity class
│   └── ViewModels.cs          -- ViewModel
├── Data/
│   └── AppDbContext.cs        -- EF Core DbContext
├── Views/
│   ├── Home/                  -- Trang chủ, about, contact
│   ├── Vehicle/               -- Danh sách, chi tiết xe
│   ├── Booking/               -- Đặt xe, đơn của tôi
│   ├── Account/               -- Login, Register
│   ├── Admin/                 -- Dashboard, quản lý
│   └── Shared/                -- Layout chung
├── wwwroot/
│   ├── css/site.css          -- Stylesheet tùy chỉnh
│   └── js/site.js            -- JavaScript
└── Scripts/
    └── CreateDatabase.sql    -- Script tạo CSDL
```

---

## Chức năng hệ thống

### Dành cho khách hàng:
- Xem danh sách phương tiện với bộ lọc nâng cao
- Xem chi tiết phương tiện và đánh giá
- Đặt xe với chọn ngày, địa điểm
- Áp dụng mã khuyến mãi
- Xem và quản lý đơn thuê cá nhân
- Hủy đơn thuê
- Đánh giá sau khi hoàn thành

### Dành cho quản trị (Admin/Staff):
- Dashboard thống kê tổng quan
- Quản lý phương tiện (CRUD)
- Quản lý đơn thuê, cập nhật trạng thái
- Quản lý khách hàng
- Quản lý mã khuyến mãi
- Xem liên hệ từ khách hàng
