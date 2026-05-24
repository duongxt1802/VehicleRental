-- ================================================
-- HỆ THỐNG CHO THUÊ PHƯƠNG TIỆN GIAO THÔNG
-- Database: VehicleRentalDB
-- Password hash: Admin@1234 (SHA256 + salt VehicleRental_Salt_2024)
-- ================================================


USE master;
GO

IF EXISTS (SELECT name FROM sys.databases WHERE name = 'VehicleRentalDB')
BEGIN
    ALTER DATABASE VehicleRentalDB SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE VehicleRentalDB;
END
GO



CREATE DATABASE VehicleRentalDB;
GO

USE VehicleRentalDB;
GO

-- ================================================
-- BẢNG: Roles
-- ================================================
CREATE TABLE Roles (
    RoleId      INT PRIMARY KEY IDENTITY(1,1),
    RoleName    NVARCHAR(50)  NOT NULL UNIQUE,
    Description NVARCHAR(200)
);

-- ================================================
-- BẢNG: Users
-- ================================================
CREATE TABLE Users (
    UserId      INT PRIMARY KEY IDENTITY(1,1),
    RoleId      INT           NOT NULL REFERENCES Roles(RoleId),
    FullName    NVARCHAR(100) NOT NULL,
    Email       NVARCHAR(150) NOT NULL UNIQUE,
    Phone       NVARCHAR(20),
    Password    NVARCHAR(500) NOT NULL,
    Address     NVARCHAR(300),
    LicenseNo   NVARCHAR(50),
    Avatar      NVARCHAR(500),
    IsActive    BIT           NOT NULL DEFAULT 1,
    CreatedAt   DATETIME2     NOT NULL DEFAULT GETDATE(),
    UpdatedAt   DATETIME2
);

-- ================================================
-- BẢNG: VehicleTypes
-- ================================================
CREATE TABLE VehicleTypes (
    TypeId      INT PRIMARY KEY IDENTITY(1,1),
    TypeName    NVARCHAR(100) NOT NULL,
    Description NVARCHAR(500),
    IconClass   NVARCHAR(100)
);

-- ================================================
-- BẢNG: Brands
-- ================================================
CREATE TABLE Brands (
    BrandId     INT PRIMARY KEY IDENTITY(1,1),
    BrandName   NVARCHAR(100) NOT NULL,
    Country     NVARCHAR(100),
    LogoUrl     NVARCHAR(500)
);

-- ================================================
-- BẢNG: Vehicles
-- ================================================
CREATE TABLE Vehicles (
    VehicleId       INT PRIMARY KEY IDENTITY(1,1),
    TypeId          INT             NOT NULL REFERENCES VehicleTypes(TypeId),
    BrandId         INT             NOT NULL REFERENCES Brands(BrandId),
    ModelName       NVARCHAR(150)   NOT NULL,
    LicensePlate    NVARCHAR(20)    NOT NULL UNIQUE,
    Year            INT,
    Color           NVARCHAR(50),
    Seats           INT,
    FuelType        NVARCHAR(50),
    Transmission    NVARCHAR(50),
    PricePerDay     DECIMAL(18,2)   NOT NULL,
    PricePerHour    DECIMAL(18,2),
    Description     NVARCHAR(MAX),
    ThumbnailUrl    NVARCHAR(500),
    Status          NVARCHAR(30)    NOT NULL DEFAULT 'Available',
    Mileage         INT             NOT NULL DEFAULT 0,
    IsActive        BIT             NOT NULL DEFAULT 1,
    CreatedAt       DATETIME2       NOT NULL DEFAULT GETDATE()
);

-- ================================================
-- BẢNG: VehicleImages
-- ================================================
CREATE TABLE VehicleImages (
    ImageId     INT PRIMARY KEY IDENTITY(1,1),
    VehicleId   INT          NOT NULL REFERENCES Vehicles(VehicleId) ON DELETE CASCADE,
    ImageUrl    NVARCHAR(500) NOT NULL,
    IsPrimary   BIT          NOT NULL DEFAULT 0,
    SortOrder   INT          NOT NULL DEFAULT 0
);

-- ================================================
-- BẢNG: Promotions
-- ================================================
CREATE TABLE Promotions (
    PromoId         INT PRIMARY KEY IDENTITY(1,1),
    PromoCode       NVARCHAR(50)    NOT NULL UNIQUE,
    Description     NVARCHAR(300),
    DiscountType    NVARCHAR(20)    NOT NULL,
    DiscountValue   DECIMAL(18,2)   NOT NULL,
    MinOrderValue   DECIMAL(18,2)   NOT NULL DEFAULT 0,
    MaxDiscount     DECIMAL(18,2),
    UsageLimit      INT,
    UsedCount       INT             NOT NULL DEFAULT 0,
    StartDate       DATETIME2       NOT NULL,
    EndDate         DATETIME2       NOT NULL,
    IsActive        BIT             NOT NULL DEFAULT 1
);

-- ================================================
-- BẢNG: Bookings
-- ================================================
CREATE TABLE Bookings (
    BookingId       INT PRIMARY KEY IDENTITY(1,1),
    UserId          INT             NOT NULL REFERENCES Users(UserId),
    VehicleId       INT             NOT NULL REFERENCES Vehicles(VehicleId),
    PromoId         INT             REFERENCES Promotions(PromoId) ON DELETE SET NULL,
    StartDate       DATETIME2       NOT NULL,
    EndDate         DATETIME2       NOT NULL,
    PickupLocation  NVARCHAR(300),
    ReturnLocation  NVARCHAR(300),
    TotalDays       INT             NOT NULL,
    BaseAmount      DECIMAL(18,2)   NOT NULL,
    DiscountAmount  DECIMAL(18,2)   NOT NULL DEFAULT 0,
    TotalAmount     DECIMAL(18,2)   NOT NULL,
    Status          NVARCHAR(30)    NOT NULL DEFAULT 'Pending',
    Note            NVARCHAR(500),
    CreatedAt       DATETIME2       NOT NULL DEFAULT GETDATE(),
    UpdatedAt       DATETIME2,
    ConfirmedAt     DATETIME2,
    CancelledAt     DATETIME2,
    CancelReason    NVARCHAR(300)
);

-- ================================================
-- BẢNG: Payments
-- ================================================
CREATE TABLE Payments (
    PaymentId       INT PRIMARY KEY IDENTITY(1,1),
    BookingId       INT             NOT NULL REFERENCES Bookings(BookingId) ON DELETE CASCADE,
    Amount          DECIMAL(18,2)   NOT NULL,
    PaymentMethod   NVARCHAR(50)    NOT NULL,
    PaymentStatus   NVARCHAR(30)    NOT NULL DEFAULT 'Pending',
    TransactionCode NVARCHAR(100),
    PaidAt          DATETIME2,
    Note            NVARCHAR(300)
);

-- ================================================
-- BẢNG: Reviews
-- ================================================
CREATE TABLE Reviews (
    ReviewId    INT PRIMARY KEY IDENTITY(1,1),
    BookingId   INT          NOT NULL REFERENCES Bookings(BookingId) ON DELETE CASCADE,
    UserId      INT          NOT NULL REFERENCES Users(UserId),
    VehicleId   INT          NOT NULL REFERENCES Vehicles(VehicleId),
    Rating      INT          NOT NULL CHECK (Rating BETWEEN 1 AND 5),
    Comment     NVARCHAR(MAX),
    CreatedAt   DATETIME2    NOT NULL DEFAULT GETDATE(),
    IsPublished BIT          NOT NULL DEFAULT 1
);

-- ================================================
-- BẢNG: MaintenanceLogs
-- ================================================
CREATE TABLE MaintenanceLogs (
    LogId           INT PRIMARY KEY IDENTITY(1,1),
    VehicleId       INT             NOT NULL REFERENCES Vehicles(VehicleId) ON DELETE CASCADE,
    MaintenanceDate DATETIME2       NOT NULL,
    Description     NVARCHAR(MAX),
    Cost            DECIMAL(18,2),
    NextDueDate     DATETIME2,
    CreatedBy       INT             REFERENCES Users(UserId),
    CreatedAt       DATETIME2       NOT NULL DEFAULT GETDATE()
);

-- ================================================
-- BẢNG: Contacts
-- ================================================
CREATE TABLE Contacts (
    ContactId   INT PRIMARY KEY IDENTITY(1,1),
    FullName    NVARCHAR(100) NOT NULL,
    Email       NVARCHAR(150),
    Phone       NVARCHAR(20),
    Subject     NVARCHAR(200),
    Message     NVARCHAR(MAX),
    IsRead      BIT           NOT NULL DEFAULT 0,
    CreatedAt   DATETIME2     NOT NULL DEFAULT GETDATE()
);

-- ================================================
-- MIGRATION HISTORY (để EF không chạy lại migration)
-- ================================================
CREATE TABLE [__EFMigrationsHistory] (
    [MigrationId]    NVARCHAR(150) NOT NULL,
    [ProductVersion] NVARCHAR(32)  NOT NULL,
    CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
);

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES ('20260410094010_InitialCreate', '8.0.0');

-- ================================================
-- INDEXES
-- ================================================
CREATE INDEX IX_Bookings_UserId    ON Bookings(UserId);
CREATE INDEX IX_Bookings_VehicleId ON Bookings(VehicleId);
CREATE INDEX IX_Bookings_PromoId   ON Bookings(PromoId);
CREATE INDEX IX_Bookings_Status    ON Bookings(Status);
CREATE INDEX IX_Vehicles_TypeId    ON Vehicles(TypeId);
CREATE INDEX IX_Vehicles_BrandId   ON Vehicles(BrandId);
CREATE INDEX IX_Vehicles_Status    ON Vehicles(Status);
CREATE UNIQUE INDEX IX_Vehicles_LicensePlate ON Vehicles(LicensePlate);
CREATE INDEX IX_Reviews_VehicleId  ON Reviews(VehicleId);
CREATE INDEX IX_Reviews_UserId     ON Reviews(UserId);
CREATE INDEX IX_Reviews_BookingId  ON Reviews(BookingId);
CREATE INDEX IX_Payments_BookingId ON Payments(BookingId);
CREATE INDEX IX_Users_RoleId       ON Users(RoleId);
CREATE UNIQUE INDEX IX_Users_Email ON Users(Email);
CREATE UNIQUE INDEX IX_Promotions_PromoCode ON Promotions(PromoCode);
CREATE INDEX IX_VehicleImages_VehicleId ON VehicleImages(VehicleId);
CREATE INDEX IX_MaintenanceLogs_VehicleId ON MaintenanceLogs(VehicleId);

-- ================================================
-- DỮ LIỆU MẪU
-- Password: Admin@1234 (dung cho ca admin, staff, customer trong INSERT Users ben duoi)
-- Hash = SHA256("Admin@1234" + "VehicleRental_Salt_2024") = SkYgfZKJzyx09P/tvPHnuhMn/WDc4YyEQb5uQ8+eJ40=
-- ================================================

-- Roles
INSERT INTO Roles (RoleName, Description) VALUES
(N'Admin',    N'Quản trị viên hệ thống'),
(N'Staff',    N'Nhân viên'),
(N'Customer', N'Khách hàng');

-- Users
INSERT INTO Users (RoleId, FullName, Email, Phone, Password, Address, IsActive, CreatedAt) VALUES
(1, N'Nguyễn Admin',   N'admin@gmail.com', N'0901234567', N'SkYgfZKJzyx09P/tvPHnuhMn/WDc4YyEQb5uQ8+eJ40=', N'123 Lê Lợi, Q.1, TP.HCM',          1, GETDATE()),
(2, N'Trần Văn Staff', N'staff@gmail.com', N'0912345678', N'SkYgfZKJzyx09P/tvPHnuhMn/WDc4YyEQb5uQ8+eJ40=', N'456 Nguyễn Huệ, Q.1, TP.HCM',       1, GETDATE()),
(3, N'Lê Thị Khách',   N'customer@gmail.com',     N'0923456789', N'SkYgfZKJzyx09P/tvPHnuhMn/WDc4YyEQb5uQ8+eJ40=', N'789 Điện Biên Phủ, Q.3, TP.HCM',    1, GETDATE());

-- VehicleTypes
INSERT INTO VehicleTypes (TypeName, Description, IconClass) VALUES
(N'Xe máy',      N'Phương tiện 2 bánh chạy xăng', N'fa-motorcycle'),
(N'Ô tô',        N'Phương tiện 4 bánh',             N'fa-car'),
(N'Xe đạp điện', N'Xe đạp sử dụng pin điện',        N'fa-bicycle'),
(N'Xe tải nhỏ',  N'Xe tải tải trọng nhỏ',           N'fa-truck'),
(N'Xe 7 chỗ',    N'Xe MPV/SUV 7 chỗ ngồi',          N'fa-van-shuttle');

-- Brands
INSERT INTO Brands (BrandName, Country) VALUES
(N'Honda',   N'Nhật Bản'),
(N'Yamaha',  N'Nhật Bản'),
(N'Toyota',  N'Nhật Bản'),
(N'Ford',    N'Mỹ'),
(N'Hyundai', N'Hàn Quốc'),
(N'VinFast', N'Việt Nam'),
(N'Suzuki',  N'Nhật Bản'),
(N'Mazda',   N'Nhật Bản');

-- Vehicles
INSERT INTO Vehicles (TypeId, BrandId, ModelName, LicensePlate, Year, Color, Seats, FuelType, Transmission, PricePerDay, PricePerHour, Description, Status, Mileage, IsActive, CreatedAt) VALUES
(1, 1, N'Honda Wave Alpha', N'51B-12345', 2022, N'Đỏ đen',   2, N'Xăng', N'Số sàn',     150000,  20000,  N'Xe máy tiết kiệm, phù hợp đi lại hàng ngày', N'Available',   0, 1, GETDATE()),
(1, 2, N'Yamaha Exciter',   N'51B-23456', 2023, N'Xanh đen', 2, N'Xăng', N'Số tự động', 200000,  25000,  N'Xe côn tay thể thao, mạnh mẽ',                N'Available',   0, 1, GETDATE()),
(1, 1, N'Honda SH 150i',    N'51B-34567', 2023, N'Trắng',    2, N'Xăng', N'Số tự động', 300000,  40000,  N'Xe tay ga cao cấp, tiện nghi',                N'Available',   0, 1, GETDATE()),
(2, 3, N'Toyota Vios',      N'51A-11111', 2022, N'Bạc',      5, N'Xăng', N'Số tự động', 800000,  100000, N'Sedan 5 chỗ tiết kiệm nhiên liệu',            N'Available',   0, 1, GETDATE()),
(2, 5, N'Hyundai i10',      N'51A-22222', 2023, N'Trắng',    5, N'Xăng', N'Số tự động', 700000,  90000,  N'Xe đô thị nhỏ gọn dễ di chuyển',             N'Available',   0, 1, GETDATE()),
(2, 6, N'VinFast Fadil',    N'51A-33333', 2022, N'Đỏ',       5, N'Xăng', N'Số tự động', 750000,  95000,  N'Xe Việt Nam, hiện đại, tiết kiệm',            N'Available',   0, 1, GETDATE()),
(5, 3, N'Toyota Innova',    N'51A-44444', 2022, N'Xám',      7, N'Dầu',  N'Số tự động', 1200000, 150000, N'MPV 7 chỗ rộng rãi thoải mái',               N'Available',   0, 1, GETDATE()),
(5, 8, N'Mazda CX-8',       N'51A-55555', 2023, N'Đen',      7, N'Xăng', N'Số tự động', 1500000, 200000, N'SUV 7 chỗ hạng sang',                         N'Available',   0, 1, GETDATE()),
(3, 6, N'VinFast Evo200',   N'51B-77777', 2023, N'Xanh lá',  2, N'Điện', N'Tự động',    200000,  25000,  N'Xe đạp điện thân thiện môi trường',           N'Available',   0, 1, GETDATE()),
(4, 4, N'Ford Transit',     N'51C-11111', 2021, N'Trắng',    NULL, N'Dầu', N'Số sàn',   1800000, 250000, N'Xe tải nhỏ, phù hợp vận chuyển hàng',         N'Maintenance', 0, 1, GETDATE());
INSERT INTO VehicleImages (VehicleId, ImageUrl, IsPrimary, SortOrder) VALUES
(1,  N'/images/vehicles/wavealpha.png',     1, 1),
(2,  N'/images/vehicles/YamahaExciter.png', 1, 1),
(3,  N'/images/vehicles/HondaSH150i.png',   1, 1),
(4,  N'/images/vehicles/ToyotaVios.png',    1, 1),
(5,  N'/images/vehicles/Hyundaii10.png',    1, 1),
(6,  N'/images/vehicles/VinFastFadil.png',  1, 1),
(7,  N'/images/vehicles/ToyotaInnova.png',  1, 1),
(8,  N'/images/vehicles/MazdaCX-8.png',     1, 1),
(9,  N'/images/vehicles/VinFastEvo200.png', 1, 1),
(10, N'/images/vehicles/FordTransit.png',   1, 1);
-- Promotions
INSERT INTO Promotions (PromoCode, Description, DiscountType, DiscountValue, MinOrderValue, MaxDiscount, UsageLimit, UsedCount, StartDate, EndDate, IsActive) VALUES
(N'WELCOME10', N'Giảm 10% cho khách hàng mới',      N'Percent', 10,    200000,  100000, 100, 0, '2024-01-01', '2025-12-31', 1),
(N'SUMMER20',  N'Khuyến mãi hè - Giảm 20%',          N'Percent', 20,    500000,  200000, 50,  0, '2024-06-01', '2024-08-31', 1),
(N'FLAT50K',   N'Giảm 50.000đ cho đơn từ 300.000đ', N'Fixed',   50000, 300000,  NULL,   200, 0, '2024-01-01', '2025-12-31', 1),
(N'VIP30',     N'Ưu đãi VIP 30%',                    N'Percent', 30,    1000000, 500000, 20,  0, '2024-01-01', '2025-12-31', 1);

-- Bookings
INSERT INTO Bookings (UserId, VehicleId, StartDate, EndDate, PickupLocation, ReturnLocation, TotalDays, BaseAmount, DiscountAmount, TotalAmount, Status, CreatedAt) VALUES
(3, 4, '2024-03-01', '2024-03-03', N'Văn phòng Q.1', N'Văn phòng Q.1', 2, 1600000, 0, 1600000, N'Completed', GETDATE()),
(3, 1, '2024-03-10', '2024-03-12', N'Văn phòng Q.1', N'Văn phòng Q.1', 2, 300000,  0, 300000,  N'Completed', GETDATE()),
(3, 7, '2024-04-01', '2024-04-04', N'Văn phòng Q.1', N'Văn phòng Q.1', 3, 3600000, 0, 3600000, N'Confirmed', GETDATE());

-- Reviews
INSERT INTO Reviews (BookingId, UserId, VehicleId, Rating, Comment, CreatedAt, IsPublished) VALUES
(1, 3, 4, 5, N'Xe sạch sẽ, chạy êm, dịch vụ rất tốt. Sẽ thuê lại!', GETDATE(), 1),
(2, 3, 1, 4, N'Xe ổn, tiết kiệm xăng, nhân viên thân thiện.',         GETDATE(), 1);

-- Payments
INSERT INTO Payments (BookingId, Amount, PaymentMethod, PaymentStatus, PaidAt) VALUES
(1, 1600000, N'BankTransfer', N'Success', '2024-03-01 10:30:00'),
(2, 300000,  N'Cash',         N'Success', '2024-03-10 09:00:00'),
(3, 3600000, N'MoMo',         N'Pending', NULL);

GO

-- ================================================
-- VIEWS
-- ================================================
CREATE VIEW vw_VehicleDetails AS
SELECT
    v.VehicleId, v.ModelName, v.LicensePlate, v.Year, v.Color,
    v.Seats, v.FuelType, v.Transmission, v.PricePerDay, v.PricePerHour,
    v.Description, v.ThumbnailUrl, v.Status, v.Mileage,
    vt.TypeName, vt.IconClass,
    b.BrandName,
    ISNULL(AVG(CAST(r.Rating AS FLOAT)), 0) AS AvgRating,
    COUNT(r.ReviewId) AS TotalReviews
FROM Vehicles v
JOIN VehicleTypes vt ON v.TypeId  = vt.TypeId
JOIN Brands b        ON v.BrandId = b.BrandId
LEFT JOIN Reviews r  ON v.VehicleId = r.VehicleId AND r.IsPublished = 1
WHERE v.IsActive = 1
GROUP BY v.VehicleId, v.ModelName, v.LicensePlate, v.Year, v.Color,
         v.Seats, v.FuelType, v.Transmission, v.PricePerDay, v.PricePerHour,
         v.Description, v.ThumbnailUrl, v.Status, v.Mileage,
         vt.TypeName, vt.IconClass, b.BrandName;
GO

CREATE VIEW vw_BookingDetails AS
SELECT
    bk.BookingId, bk.StartDate, bk.EndDate, bk.TotalDays,
    bk.BaseAmount, bk.DiscountAmount, bk.TotalAmount,
    bk.Status AS BookingStatus, bk.PickupLocation, bk.ReturnLocation,
    bk.CreatedAt, bk.Note,
    u.UserId, u.FullName AS CustomerName, u.Email, u.Phone,
    v.VehicleId, v.ModelName, v.LicensePlate,
    vt.TypeName, b.BrandName,
    p.PaymentId, p.PaymentMethod, p.PaymentStatus, p.PaidAt
FROM Bookings bk
JOIN Users u         ON bk.UserId    = u.UserId
JOIN Vehicles v      ON bk.VehicleId = v.VehicleId
JOIN VehicleTypes vt ON v.TypeId     = vt.TypeId
JOIN Brands b        ON v.BrandId    = b.BrandId
LEFT JOIN Payments p ON bk.BookingId = p.BookingId;
GO

PRINT N'=== Database VehicleRentalDB tạo thành công! ===';
PRINT N'=== Login: admin@gmail.com/ Admin@1234 ===';

USE VehicleRentalDB;

UPDATE Vehicles SET ThumbnailUrl = N'/images/vehicles/wavealpha.png'     WHERE VehicleId = 1;
UPDATE Vehicles SET ThumbnailUrl = N'/images/vehicles/YamahaExciter.png' WHERE VehicleId = 2;
UPDATE Vehicles SET ThumbnailUrl = N'/images/vehicles/HondaSH150i.png'   WHERE VehicleId = 3;
UPDATE Vehicles SET ThumbnailUrl = N'/images/vehicles/ToyotaVios.png'    WHERE VehicleId = 4;
UPDATE Vehicles SET ThumbnailUrl = N'/images/vehicles/Hyundaii10.png'    WHERE VehicleId = 5;
UPDATE Vehicles SET ThumbnailUrl = N'/images/vehicles/VinFastFadil.png'  WHERE VehicleId = 6;
UPDATE Vehicles SET ThumbnailUrl = N'/images/vehicles/ToyotaInnova.png'  WHERE VehicleId = 7;
UPDATE Vehicles SET ThumbnailUrl = N'/images/vehicles/MazdaCX-8.png'     WHERE VehicleId = 8;
UPDATE Vehicles SET ThumbnailUrl = N'/images/vehicles/VinFastEvo200.png' WHERE VehicleId = 9;
UPDATE Vehicles SET ThumbnailUrl = N'/images/vehicles/FordTransit.png'   WHERE VehicleId = 10;

