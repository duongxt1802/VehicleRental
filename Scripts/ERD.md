# Sơ đồ ERD - VehicleRentalDB

## Quan hệ giữa các bảng

```
Roles (1) ──────< (N) Users
Users (1) ──────< (N) Bookings
Users (1) ──────< (N) Reviews

VehicleTypes (1) ──────< (N) Vehicles
Brands (1) ──────< (N) Vehicles
Vehicles (1) ──────< (N) VehicleImages
Vehicles (1) ──────< (N) Bookings
Vehicles (1) ──────< (N) Reviews
Vehicles (1) ──────< (N) MaintenanceLogs

Bookings (1) ──────< (N) Payments
Bookings (1) ──────< (N) Reviews
Promotions (1) ──────< (N) Bookings
```

## Chi tiết các trường quan trọng

### Vehicles.Status
- `Available` — Xe sẵn sàng cho thuê
- `Rented`    — Đang được thuê
- `Maintenance` — Đang bảo dưỡng
- `Inactive`  — Ngừng hoạt động

### Bookings.Status
- `Pending`   — Chờ xác nhận
- `Confirmed` — Admin đã xác nhận
- `Active`    — Khách đang thuê xe
- `Completed` — Đã trả xe
- `Cancelled` — Đã hủy

### Payments.PaymentStatus
- `Pending`   — Chờ thanh toán
- `Success`   — Đã thanh toán
- `Failed`    — Thanh toán thất bại
- `Refunded`  — Đã hoàn tiền

### Promotions.DiscountType
- `Percent`   — Giảm theo %
- `Fixed`     — Giảm số tiền cố định
