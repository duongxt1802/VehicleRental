using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VehicleRental.Data;
using VehicleRental.Models;

namespace VehicleRental.Controllers
{
    [Authorize]
    public class BookingController : Controller
    {
        private readonly AppDbContext _context;

        public BookingController(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Create(int vehicleId, DateTime? startDate, DateTime? endDate)
        {
            var vehicle = await _context.Vehicles
                .Include(v => v.VehicleType)
                .Include(v => v.Brand)
                .Include(v => v.VehicleImages)
                .FirstOrDefaultAsync(v => v.VehicleId == vehicleId && v.IsActive && v.Status == "Available");

            if (vehicle == null)
            {
                TempData["Error"] = "Xe không khả dụng hoặc đã có khách thuê / đặt. Vui lòng chọn phương tiện khác.";
                return RedirectToAction("Index", "Vehicle");
            }

            var model = new BookingCreateViewModel
            {
                VehicleId = vehicleId,
                Vehicle = vehicle,
                StartDate = startDate ?? DateTime.Today.AddDays(1),
                EndDate = endDate ?? DateTime.Today.AddDays(2)
            };

            CalculateAmount(model, vehicle);
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(BookingCreateViewModel model)
        {
            var vehicle = await _context.Vehicles
                .Include(v => v.VehicleType)
                .Include(v => v.Brand)
                .Include(v => v.VehicleImages)
                .FirstOrDefaultAsync(v => v.VehicleId == model.VehicleId);

            if (vehicle == null) return NotFound();

            if (vehicle.Status != "Available" || !vehicle.IsActive)
                ModelState.AddModelError(string.Empty,
                    "Xe hiện không cho đặt mới (đã có khách thuê, bảo trì hoặc tạm ngưng). Vui lòng chọn xe khác.");

            if (model.StartDate < DateTime.Today)
                ModelState.AddModelError("StartDate", "Ngay bat dau phai tu hom nay tro di.");

            if (model.EndDate <= model.StartDate)
                ModelState.AddModelError("EndDate", "Ngay ket thuc phai sau ngay bat dau.");

            var datesOk = model.StartDate.Date >= DateTime.Today.Date && model.EndDate > model.StartDate;
            if (datesOk && vehicle.Status == "Available" && vehicle.IsActive)
            {
                if (await BookingAvailabilityQueries.HasOverlappingBookingAsync(_context, model.VehicleId, model.StartDate, model.EndDate))
                    ModelState.AddModelError(string.Empty,
                        "Xe đã có khách đặt trong khoảng thời gian bạn chọn. Vui lòng đổi ngày hoặc chọn xe khác.");
            }

            Promotion? promo = null;
            if (!string.IsNullOrEmpty(model.PromoCode))
            {
                var promoCode = model.PromoCode.Trim();
                promo = await _context.Promotions
                    .FirstOrDefaultAsync(p => p.PromoCode == promoCode && p.IsActive);

                if (promo == null)
                {
                    ModelState.AddModelError("PromoCode", "Ma giam gia khong ton tai hoac da ngung hoat dong.");
                }
                else
                {
                    var totalDays = Math.Max(1, (int)(model.EndDate - model.StartDate).TotalDays);
                    var baseAmount = vehicle.PricePerDay * totalDays;
                    var promoValidationError = GetPromotionValidationError(promo, baseAmount);
                    if (!string.IsNullOrEmpty(promoValidationError))
                    {
                        ModelState.AddModelError("PromoCode", promoValidationError);
                        promo = null;
                    }
                }
            }

            if (!ModelState.IsValid)
            {
                model.Vehicle = vehicle;
                CalculateAmount(model, vehicle, promo);
                return View(model);
            }

            var userId = GetCurrentUserId();
            CalculateAmount(model, vehicle, promo);

            var booking = new Booking
            {
                UserId = userId,
                VehicleId = model.VehicleId,
                PromoId = promo?.PromoId,
                StartDate = model.StartDate,
                EndDate = model.EndDate,
                PickupLocation = model.PickupLocation,
                ReturnLocation = model.ReturnLocation,
                TotalDays = model.TotalDays,
                BaseAmount = model.BaseAmount,
                DiscountAmount = model.DiscountAmount,
                TotalAmount = model.TotalAmount,
                Note = model.Note,
                Status = "Pending"
            };

            _context.Bookings.Add(booking);

            if (promo != null)
                promo.UsedCount++;

            await _context.SaveChangesAsync();

            TempData["Success"] = $"Dat xe thanh cong! Ma don: #{booking.BookingId}";
            return RedirectToAction("Create", "Payment", new { bookingId = booking.BookingId });
        }

        public async Task<IActionResult> Details(int id)
        {
            var userId = GetCurrentUserId();
            var booking = await _context.Bookings
                .Include(b => b.Vehicle).ThenInclude(v => v!.VehicleType)
                .Include(b => b.Vehicle).ThenInclude(v => v!.Brand)
                .Include(b => b.User)
                .Include(b => b.Promotion)
                .Include(b => b.Payments)
                .Include(b => b.Reviews)
                .FirstOrDefaultAsync(b => b.BookingId == id && b.UserId == userId);

            if (booking == null) return NotFound();
            return View(booking);
        }

        public async Task<IActionResult> MyBookings()
        {
            var userId = GetCurrentUserId();
            var bookings = await _context.Bookings
                .Include(b => b.Vehicle).ThenInclude(v => v!.Brand)
                .Include(b => b.Vehicle).ThenInclude(v => v!.VehicleType)
                .Include(b => b.Payments)
                .Where(b => b.UserId == userId)
                .OrderByDescending(b => b.CreatedAt)
                .ToListAsync();

            return View(bookings);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id, string reason)
        {
            var userId = GetCurrentUserId();
            var booking = await _context.Bookings
                .FirstOrDefaultAsync(b => b.BookingId == id && b.UserId == userId);

            if (booking == null) return NotFound();

            if (booking.Status != "Pending" && booking.Status != "Confirmed")
            {
                TempData["Error"] = "Khong the huy don hang nay.";
                return RedirectToAction("Details", new { id });
            }

            booking.Status = "Cancelled";
            booking.CancelledAt = DateTime.Now;
            booking.CancelReason = reason;
            booking.UpdatedAt = DateTime.Now;

            var vehicle = await _context.Vehicles.FindAsync(booking.VehicleId);
            if (vehicle != null && vehicle.Status == "Rented")
                vehicle.Status = "Available";

            await _context.SaveChangesAsync();
            TempData["Success"] = "Huy don hang thanh cong.";
            return RedirectToAction("MyBookings");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddReview(int bookingId, int vehicleId, int rating, string comment)
        {
            var userId = GetCurrentUserId();
            var booking = await _context.Bookings
                .FirstOrDefaultAsync(b => b.BookingId == bookingId && b.UserId == userId && b.Status == "Completed");

            if (booking == null)
            {
                TempData["Error"] = "Ban khong the danh gia don hang nay.";
                return RedirectToAction("MyBookings");
            }

            var existing = await _context.Reviews.AnyAsync(r => r.BookingId == bookingId);
            if (existing)
            {
                TempData["Error"] = "Ban da danh gia don hang nay roi.";
                return RedirectToAction("Details", new { id = bookingId });
            }

            var review = new Review
            {
                BookingId = bookingId,
                UserId = userId,
                VehicleId = vehicleId,
                Rating = rating,
                Comment = comment
            };

            _context.Reviews.Add(review);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Cam on ban da danh gia!";
            return RedirectToAction("Details", new { id = bookingId });
        }
        private void CalculateAmount(BookingCreateViewModel model, Vehicle vehicle, Promotion? promo = null)
        {
            model.TotalDays = Math.Max(1, (int)(model.EndDate - model.StartDate).TotalDays);
            model.BaseAmount = vehicle.PricePerDay * model.TotalDays;

            if (promo != null && promo.IsValid && model.BaseAmount >= promo.MinOrderValue)
            {
                model.DiscountAmount = promo.DiscountType == "Percent"
                    ? model.BaseAmount * promo.DiscountValue / 100
                    : promo.DiscountValue;

                if (promo.MaxDiscount.HasValue)
                    model.DiscountAmount = Math.Min(model.DiscountAmount, promo.MaxDiscount.Value);
            }

            model.TotalAmount = model.BaseAmount - model.DiscountAmount;
        }

        private int GetCurrentUserId()
        {
            var claim = User.FindFirst("UserId");
            return claim != null ? int.Parse(claim.Value) : 0;
        }

        private static string? GetPromotionValidationError(Promotion promo, decimal baseAmount)
        {
            if (!promo.IsValid)
                return "Ma giam gia da het han, chua den thoi gian su dung hoac da het luot.";

            if (baseAmount < promo.MinOrderValue)
                return $"Don hang toi thieu {promo.MinOrderValue:N0}d moi duoc ap ma nay.";

            return null;
        }
    }
}
