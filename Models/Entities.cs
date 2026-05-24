using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VehicleRental.Models
{
    public class Role
    {
        [Key] public int RoleId { get; set; }
        [Required, StringLength(50)] public string RoleName { get; set; } = "";
        public string? Description { get; set; }
        public ICollection<User> Users { get; set; } = new List<User>();
    }

    public class User
    {
        [Key] public int UserId { get; set; }
        public int RoleId { get; set; }
        [Required, StringLength(100)] public string FullName { get; set; } = "";
        [Required, EmailAddress, StringLength(150)] public string Email { get; set; } = "";
        [StringLength(20)] public string? Phone { get; set; }
        [Required] public string Password { get; set; } = "";
        public string? Address { get; set; }
        public string? LicenseNo { get; set; }
        public string? Avatar { get; set; }
        public bool IsActive { get; set; } = true;
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public DateTime? UpdatedAt { get; set; }
        public Role? Role { get; set; }
        public ICollection<Booking> Bookings { get; set; } = new List<Booking>();
        public ICollection<Review> Reviews { get; set; } = new List<Review>();
        public ICollection<ChatMessage> SentMessages { get; set; } = new List<ChatMessage>();
        public ICollection<ChatMessage> ReceivedMessages { get; set; } = new List<ChatMessage>();
    }

    public class VehicleType
    {
        [Key]
        [Required(ErrorMessage = "Vui lòng chọn loại xe")]
        public int TypeId { get; set; }
        [Required, StringLength(100)] public string TypeName { get; set; } = "";
        public string? Description { get; set; }
        public string? IconClass { get; set; }
        public ICollection<Vehicle> Vehicles { get; set; } = new List<Vehicle>();
    }

    public class Brand
    {
        [Key]
        [Required(ErrorMessage = "Vui lòng chọn hãng xe")]
        public int BrandId { get; set; }
        [Required, StringLength(100)] public string BrandName { get; set; } = "";
        public string? Country { get; set; }
        public string? LogoUrl { get; set; }
        public ICollection<Vehicle> Vehicles { get; set; } = new List<Vehicle>();
    }

    public class Vehicle
    {
        [Key] public int VehicleId { get; set; }
        public int TypeId { get; set; }
        public int BrandId { get; set; }
        [Required(ErrorMessage = "Vui lòng nhập tên xe")]
        public string ModelName { get; set; } = "";
        [Required(ErrorMessage = "Vui lòng nhập biển số")] 
        public string LicensePlate { get; set; } = "";
        public int? Year { get; set; }
        public string? Color { get; set; }
        public int? Seats { get; set; }
        public string? FuelType { get; set; }
        public string? Transmission { get; set; }
        [Required(ErrorMessage = "Vui lòng nhập giá/ngày"), Column(TypeName = "decimal(18,2)")] public decimal PricePerDay { get; set; }
        [Column(TypeName = "decimal(18,2)")] public decimal? PricePerHour { get; set; }
        public string? Description { get; set; }
        public string? ThumbnailUrl { get; set; }
        [StringLength(30)] public string Status { get; set; } = "Available";
        public int Mileage { get; set; }
        public bool IsActive { get; set; } = true;
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public VehicleType? VehicleType { get; set; }
        public Brand? Brand { get; set; }
        public ICollection<VehicleImage> VehicleImages { get; set; } = new List<VehicleImage>();
        public ICollection<Booking> Bookings { get; set; } = new List<Booking>();
        public ICollection<Review> Reviews { get; set; } = new List<Review>();
        public ICollection<MaintenanceLog> MaintenanceLogs { get; set; } = new List<MaintenanceLog>();

        [NotMapped] public double AvgRating => Reviews.Any() ? Reviews.Average(r => r.Rating) : 0;

        /// <summary>Ảnh hiển thị khắp hệ thống: URL thu nhỏ hoặc ảnh chính trong bộ sưu tập.</summary>
        [NotMapped]
        public string? DisplayImageUrl
        {
            get
            {
                if (!string.IsNullOrWhiteSpace(ThumbnailUrl))
                    return ThumbnailUrl.Trim();
                return VehicleImages
                    .OrderByDescending(i => i.IsPrimary)
                    .ThenBy(i => i.SortOrder)
                    .ThenBy(i => i.ImageId)
                    .Select(i => i.ImageUrl)
                    .FirstOrDefault(u => !string.IsNullOrWhiteSpace(u))
                    ?.Trim();
            }
        }

        [NotMapped]
        public string StatusText => Status switch
        {
            "Available" => "Sẵn sàng", "Rented" => "Đang thuê",
            "Maintenance" => "Bảo dưỡng", "Inactive" => "Ngừng HĐ", _ => Status
        };
        [NotMapped]
        public string StatusBadge => Status switch
        {
            "Available" => "success", "Rented" => "warning",
            "Maintenance" => "info", _ => "secondary"
        };
    }

    public class VehicleImage
    {
        [Key] public int ImageId { get; set; }
        public int VehicleId { get; set; }
        [Required] public string? ImageUrl { get; set; } = "";
        public bool IsPrimary { get; set; } = false;
        public int SortOrder { get; set; } = 0;
        public Vehicle? Vehicle { get; set; }

    }

    public class Promotion
    {
        [Key] public int PromoId { get; set; }
        [Required, StringLength(50)] public string PromoCode { get; set; } = "";
        public string? Description { get; set; }
        [Required, StringLength(20)] public string DiscountType { get; set; } = "Percent";
        [Column(TypeName = "decimal(18,2)")] public decimal DiscountValue { get; set; }
        [Column(TypeName = "decimal(18,2)")] public decimal MinOrderValue { get; set; } = 0;
        [Column(TypeName = "decimal(18,2)")] public decimal? MaxDiscount { get; set; }
        public int? UsageLimit { get; set; }
        public int UsedCount { get; set; } = 0;
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public bool IsActive { get; set; } = true;
        public ICollection<Booking> Bookings { get; set; } = new List<Booking>();
        [NotMapped]
        public bool IsValid => IsActive && DateTime.Now >= StartDate && DateTime.Now <= EndDate
                               && (UsageLimit == null || UsedCount < UsageLimit);
    }

    public class Booking
    {
        [Key] public int BookingId { get; set; }
        public int UserId { get; set; }
        public int VehicleId { get; set; }
        public int? PromoId { get; set; }
        [Required] public DateTime StartDate { get; set; }
        [Required] public DateTime EndDate { get; set; }
        public string? PickupLocation { get; set; }
        public string? ReturnLocation { get; set; }
        public int TotalDays { get; set; }
        [Column(TypeName = "decimal(18,2)")] public decimal BaseAmount { get; set; }
        [Column(TypeName = "decimal(18,2)")] public decimal DiscountAmount { get; set; } = 0;
        [Column(TypeName = "decimal(18,2)")] public decimal TotalAmount { get; set; }
        [StringLength(30)] public string Status { get; set; } = "Pending";
        public string? Note { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public DateTime? UpdatedAt { get; set; }
        public DateTime? ConfirmedAt { get; set; }
        public DateTime? CancelledAt { get; set; }
        public string? CancelReason { get; set; }

        public User? User { get; set; }
        public Vehicle? Vehicle { get; set; }
        public Promotion? Promotion { get; set; }
        public ICollection<Payment> Payments { get; set; } = new List<Payment>();
        public ICollection<Review> Reviews { get; set; } = new List<Review>();

        [NotMapped]
        public string StatusText => Status switch
        {
            "Pending" => "Chờ xác nhận", "Confirmed" => "Đã xác nhận",
            "Active" => "Đang thuê", "Completed" => "Hoàn thành",
            "Cancelled" => "Đã hủy", _ => Status
        };
        [NotMapped]
        public string StatusBadge => Status switch
        {
            "Pending" => "warning", "Confirmed" => "info",
            "Active" => "primary", "Completed" => "success",
            "Cancelled" => "danger", _ => "secondary"
        };
    }

    public class Payment
    {
        [Key] public int PaymentId { get; set; }
        public int BookingId { get; set; }
        [Column(TypeName = "decimal(18,2)")] public decimal Amount { get; set; }
        [Required, StringLength(50)] public string PaymentMethod { get; set; } = "";
        [StringLength(30)] public string PaymentStatus { get; set; } = "Pending";
        public string? TransactionCode { get; set; }
        public DateTime? PaidAt { get; set; }
        public string? Note { get; set; }
        public Booking? Booking { get; set; }
    }

    public class Review
    {
        [Key] public int ReviewId { get; set; }
        public int BookingId { get; set; }
        public int UserId { get; set; }
        public int VehicleId { get; set; }
        [Range(1, 5)] public int Rating { get; set; }
        public string? Comment { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public bool IsPublished { get; set; } = true;
        public Booking? Booking { get; set; }
        public User? User { get; set; }
        public Vehicle? Vehicle { get; set; }
    }

    public class MaintenanceLog
    {
        [Key] public int LogId { get; set; }
        public int VehicleId { get; set; }
        public DateTime MaintenanceDate { get; set; }
        public string? Description { get; set; }
        [Column(TypeName = "decimal(18,2)")] public decimal? Cost { get; set; }
        public DateTime? NextDueDate { get; set; }
        public int? CreatedBy { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public Vehicle? Vehicle { get; set; }
    }

    public class Contact
    {
        [Key] public int ContactId { get; set; }
        [Required, StringLength(100)] public string FullName { get; set; } = "";
        [EmailAddress] public string? Email { get; set; }
        public string? Phone { get; set; }
        public string? Subject { get; set; }
        public string? Message { get; set; }
        public bool IsRead { get; set; } = false;
        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }

    public class ChatMessage
    {
        [Key] public int MessageId { get; set; }
        public int SenderUserId { get; set; }
        public int ReceiverUserId { get; set; }
        [Required, StringLength(1000)] public string Content { get; set; } = "";
        public bool IsRead { get; set; } = false;
        public DateTime SentAt { get; set; } = DateTime.Now;

        public User? Sender { get; set; }
        public User? Receiver { get; set; }
    }
}
