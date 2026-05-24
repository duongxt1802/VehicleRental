using System.ComponentModel.DataAnnotations;

namespace VehicleRental.Models
{
    // ================= LOGIN =================
    public class LoginViewModel
    {
       
        [Required(ErrorMessage = "Vui long nhap email")]
        [MinLength(10, ErrorMessage = "Email toi thieu 10 ky tu")]
        [RegularExpression(
            @"^(?=.{10,})[a-zA-Z0-9._]+@[a-zA-Z0-9]+\.(com)$",
            ErrorMessage = "Email phai co @ va duoi .com")]
        public string Email { get; set; } = "";

        [Required(ErrorMessage = "Vui long nhap mat khau")]
        [MinLength(10, ErrorMessage = "Mat khau toi thieu 10 ky tu")]
        [DataType(DataType.Password)]
        [RegularExpression(
            @"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[!@#$%^&*]).{10,}$",
            ErrorMessage = "Mat khau phai co hoa, thuong, so, ky tu dac biet")]
        public string Password { get; set; } = "";

        public bool RememberMe { get; set; }
    }

    // ================= REGISTER =================
    public class RegisterViewModel
    {
        
        [Required(ErrorMessage = "Vui long nhap ho ten")]
        [MinLength(2, ErrorMessage = "Phai co it nhat 2 tu")]
        [MaxLength(20, ErrorMessage = "Khong vuot qua 20 ky tu")]
        [RegularExpression(@"^[a-zA-Z\s]+$",
            ErrorMessage = "Khong chua ky tu dac biet")]
        public string FullName { get; set; } = "";

        
        [Required(ErrorMessage = "Vui long nhap email")]
        [MinLength(10)]
        [RegularExpression(
            @"^(?=.{10,})[a-zA-Z0-9._]+@[a-zA-Z0-9]+\.(com)$",
            ErrorMessage = "Email phai co @ va duoi .com")]
        public string Email { get; set; } = "";

        
        [Required(ErrorMessage = "Vui long nhap so dien thoai")]
        [RegularExpression(@"^09[0-9]{8}$",
            ErrorMessage = "SDT phai bat dau 09 va 10 so")]
        public string Phone { get; set; } = "";

        
        [Required(ErrorMessage = "Vui long nhap mat khau")]
        [MinLength(10)]
        [DataType(DataType.Password)]
        [RegularExpression(
            @"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[!@#$%^&*]).{10,}$",
            ErrorMessage = "Mat khau phai co hoa, thuong, so, ky tu dac biet")]
        public string Password { get; set; } = "";

        [Required]
        [Compare("Password", ErrorMessage = "Mat khau khong khop")]
        public string ConfirmPassword { get; set; } = "";

        [Required(ErrorMessage = "Vui long nhap ma xac thuc")]
        public string VerificationCode { get; set; } = "";

        public string? Address { get; set; }
        public string? LicenseNo { get; set; }
    }

    public class ResetPasswordViewModel
    {
        [Required(ErrorMessage = "Vui long nhap email")]
        [EmailAddress(ErrorMessage = "Email khong hop le")]
        public string Email { get; set; } = "";

        [Required(ErrorMessage = "Vui long nhap mat khau moi")]
        [MinLength(10)]
        [DataType(DataType.Password)]
        [RegularExpression(
            @"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[!@#$%^&*]).{10,}$",
            ErrorMessage = "Mat khau phai co hoa, thuong, so, ky tu dac biet")]
        public string NewPassword { get; set; } = "";

        [Required]
        [Compare("NewPassword", ErrorMessage = "Mat khau xac nhan khong khop")]
        [DataType(DataType.Password)]
        public string ConfirmPassword { get; set; } = "";

        [Required(ErrorMessage = "Vui long nhap ma xac thuc")]
        public string VerificationCode { get; set; } = "";
    }

    // ================= VEHICLE SEARCH =================
    public class VehicleSearchViewModel
    {
        public int? TypeId { get; set; }
        public int? BrandId { get; set; }
        public string? Keyword { get; set; }
        public decimal? MinPrice { get; set; }
        public decimal? MaxPrice { get; set; }
        public string? FuelType { get; set; }
        public string? Transmission { get; set; }
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public string SortBy { get; set; } = "price_asc";

        public List<Vehicle> Vehicles { get; set; } = new();
        public List<VehicleType> VehicleTypes { get; set; } = new();
        public List<Brand> Brands { get; set; } = new();
    }

    // ================= BOOKING =================
    public class BookingCreateViewModel
    {
        public int VehicleId { get; set; }

        [Required(ErrorMessage = "Vui long chon ngay bat dau")]
        public DateTime StartDate { get; set; } = DateTime.Today.AddDays(1);

        [Required(ErrorMessage = "Vui long chon ngay ket thuc")]
        public DateTime EndDate { get; set; } = DateTime.Today.AddDays(2);

        public string? PickupLocation { get; set; }
        public string? ReturnLocation { get; set; }
        public string? PromoCode { get; set; }
        public string? Note { get; set; }

        public Vehicle? Vehicle { get; set; }
        public decimal BaseAmount { get; set; }
        public decimal DiscountAmount { get; set; }
        public decimal TotalAmount { get; set; }
        public int TotalDays { get; set; }
        public string? WarningMessage { get; set; }
    }

    // ================= PAYMENT =================
    public class PaymentCreateViewModel
    {
        public int BookingId { get; set; }
        public decimal Amount { get; set; }
        public string VehicleName { get; set; } = "";
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public int TotalDays { get; set; }

        [Required(ErrorMessage = "Vui long chon phuong thuc thanh toan")]
        public string PaymentMethod { get; set; } = "Cash";

        public string? Note { get; set; }
        public string TransferContent { get; set; } = "";
        public string? CardHolderName { get; set; }
        public string? CardNumber { get; set; }
        public string? ExpiryDate { get; set; }
        public string? Cvv { get; set; }
        public string BookingStatus { get; set; } = "Pending";
        public bool HasPaidPayment { get; set; }
        public bool HasPendingPayment { get; set; }
    }

    // ================= ADMIN PROMOTION (FORM) =================
    public class PromotionFormViewModel
    {
        public int PromoId { get; set; }

        [Required(ErrorMessage = "Vui long nhap ma khuyen mai")]
        [StringLength(50, ErrorMessage = "Ma toi da 50 ky tu")]
        public string PromoCode { get; set; } = "";

        public string? Description { get; set; }

        [Required(ErrorMessage = "Vui long chon loai giam gia")]
        [StringLength(20)]
        public string DiscountType { get; set; } = "Percent";

        [Required]
        public decimal DiscountValue { get; set; }

        public decimal MinOrderValue { get; set; }

        public decimal? MaxDiscount { get; set; }

        public int? UsageLimit { get; set; }

        public int UsedCount { get; set; }

        [Required]
        public DateTime StartDate { get; set; } = DateTime.Today;

        [Required]
        public DateTime EndDate { get; set; } = DateTime.Today.AddMonths(1);

        public bool IsActive { get; set; } = true;
    }

    // ================= DASHBOARD =================
    public class DashboardViewModel
    {
        public int TotalVehicles { get; set; }
        public int AvailableVehicles { get; set; }
        public int TotalBookings { get; set; }
        public int PendingBookings { get; set; }
        public int ActiveBookings { get; set; }
        public int TotalCustomers { get; set; }
        public decimal TotalRevenue { get; set; }
        public decimal MonthlyRevenue { get; set; }

        public List<Booking> RecentBookings { get; set; } = new();
        public List<Vehicle> PopularVehicles { get; set; } = new();
        public List<string> RevenueChartLabels { get; set; } = new();
        public List<decimal> RevenueChartValues { get; set; } = new();
        public List<Payment> RecentTransactions { get; set; } = new();
    }

    // ================= USER PROFILE =================
    public class UserProfileViewModel
    {
        public int UserId { get; set; }

        [Required]
        public string FullName { get; set; } = "";

        public string? Phone { get; set; }
        public string? Address { get; set; }
        public string? LicenseNo { get; set; }

        public string? CurrentPassword { get; set; }
        public string? NewPassword { get; set; }
        public string? ConfirmPassword { get; set; }
    }

    // ================= PAYMENT HISTORY =================
    public class PaymentHistoryViewModel
    {
        public List<Payment> Payments { get; set; } = new();
        public decimal TotalPaidAmount { get; set; }
        public int PaidTransactionCount { get; set; }
    }

    // ================= CHAT =================
    public class ChatConversationViewModel
    {
        public int CurrentUserId { get; set; }
        public int? SelectedUserId { get; set; }
        public string SelectedUserName { get; set; } = "";
        public bool IsAdminView { get; set; }

        public List<User> Customers { get; set; } = new();
        public List<ChatMessage> Messages { get; set; } = new();
    }
}