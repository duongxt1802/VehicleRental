using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VehicleRental.Data;
using VehicleRental.Models;

namespace VehicleRental.Controllers
{
    [Authorize]
    public class PaymentController : Controller
    {
        private readonly AppDbContext _context;

        public PaymentController(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Create(int bookingId)
        {
            var booking = await GetOwnedBookingWithPayments(bookingId);
            if (booking == null) return NotFound();

            var model = BuildPaymentCreateModel(booking);
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(PaymentCreateViewModel model)
        {
            var booking = await GetOwnedBookingWithPayments(model.BookingId);
            if (booking == null) return NotFound();
            var transferContent = BuildTransferContent(booking);
            var paymentNote = BuildPaymentNote(model, transferContent);

            if (booking.Status != "Pending" && booking.Status != "Confirmed")
                ModelState.AddModelError(string.Empty, "Don hang khong o trang thai co the thanh toan.");

            if (booking.Payments.Any(p => p.PaymentStatus == "Paid"))
                ModelState.AddModelError(string.Empty, "Don hang nay da duoc thanh toan.");

            if (!ModelState.IsValid)
            {
                var invalidModel = BuildPaymentCreateModel(booking, model.PaymentMethod, transferContent, model);
                return View(invalidModel);
            }

            var pending = booking.Payments.FirstOrDefault(p => p.PaymentStatus == "Pending");
            if (pending == null)
            {
                pending = new Payment
                {
                    BookingId = booking.BookingId,
                    Amount = booking.TotalAmount,
                    PaymentMethod = model.PaymentMethod,
                    PaymentStatus = "Pending",
                    Note = paymentNote
                };
                _context.Payments.Add(pending);
            }
            else
            {
                pending.PaymentMethod = model.PaymentMethod;
                pending.Note = paymentNote;
            }

            await _context.SaveChangesAsync();
            TempData["Success"] = "Da tao yeu cau thanh toan. Vui long hoan tat thanh toan.";
            return RedirectToAction(nameof(Create), new { bookingId = booking.BookingId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConfirmPaid(int bookingId)
        {
            var booking = await GetOwnedBookingWithPayments(bookingId);
            if (booking == null) return NotFound();

            if (booking.Status != "Pending" && booking.Status != "Confirmed")
            {
                TempData["Error"] = "Don hang khong o trang thai co the xac nhan thanh toan.";
                return RedirectToAction("Details", "Booking", new { id = bookingId });
            }

            if (booking.Status == "Pending" && booking.Vehicle != null && booking.Vehicle.Status != "Available")
            {
                TempData["Error"] =
                    "Xe không còn sẵn sàng để thanh toán (đã có khách được xác nhận thuê / trạng thái xe đã đổi). Vui lòng hủy đơn hoặc chọn xe khác.";
                return RedirectToAction("Details", "Booking", new { id = bookingId });
            }

            var payment = booking.Payments.FirstOrDefault(p => p.PaymentStatus == "Pending")
                          ?? booking.Payments.FirstOrDefault();
            if (payment == null)
            {
                payment = new Payment
                {
                    BookingId = booking.BookingId,
                    Amount = booking.TotalAmount,
                    PaymentMethod = "Cash",
                    PaymentStatus = "Pending"
                };
                _context.Payments.Add(payment);
            }

            payment.PaymentStatus = "Paid";
            payment.PaidAt = DateTime.Now;

            booking.Status = "Confirmed";
            booking.ConfirmedAt = DateTime.Now;
            booking.UpdatedAt = DateTime.Now;

            if (booking.Vehicle != null)
                booking.Vehicle.Status = "Rented";

            await _context.SaveChangesAsync();

            TempData["Success"] = "Da xac nhan thanh toan thanh cong!";
            return RedirectToAction("Details", "Booking", new { id = bookingId });
        }

        public async Task<IActionResult> History()
        {
            var userId = GetCurrentUserId();
            var payments = await _context.Payments
                .Include(p => p.Booking).ThenInclude(b => b!.Vehicle).ThenInclude(v => v!.Brand)
                .Where(p => p.Booking != null && p.Booking.UserId == userId)
                .OrderByDescending(p => p.PaidAt ?? p.Booking!.CreatedAt)
                .ToListAsync();

            var model = new PaymentHistoryViewModel
            {
                Payments = payments,
                TotalPaidAmount = payments.Where(p => p.PaymentStatus == "Paid").Sum(p => p.Amount),
                PaidTransactionCount = payments.Count(p => p.PaymentStatus == "Paid")
            };

            return View(model);
        }

        private async Task<Booking?> GetOwnedBookingWithPayments(int bookingId)
        {
            var userId = GetCurrentUserId();
            return await _context.Bookings
                .Include(b => b.Vehicle).ThenInclude(v => v!.Brand)
                .Include(b => b.Vehicle).ThenInclude(v => v!.VehicleType)
                .Include(b => b.Payments)
                .FirstOrDefaultAsync(b => b.BookingId == bookingId && b.UserId == userId);
        }

        private static PaymentCreateViewModel BuildPaymentCreateModel(Booking booking, string? paymentMethod = null, string? transferContent = null, PaymentCreateViewModel? sourceModel = null)
        {
            var vehicleName = $"{booking.Vehicle?.Brand?.BrandName} {booking.Vehicle?.ModelName}".Trim();
            var autoTransferContent = transferContent ?? BuildTransferContent(booking);
            return new PaymentCreateViewModel
            {
                BookingId = booking.BookingId,
                Amount = booking.TotalAmount,
                StartDate = booking.StartDate,
                EndDate = booking.EndDate,
                TotalDays = booking.TotalDays,
                VehicleName = vehicleName,
                PaymentMethod = paymentMethod ?? booking.Payments.FirstOrDefault()?.PaymentMethod ?? "Cash",
                Note = autoTransferContent,
                TransferContent = autoTransferContent,
                CardHolderName = sourceModel?.CardHolderName,
                CardNumber = sourceModel?.CardNumber,
                ExpiryDate = sourceModel?.ExpiryDate,
                Cvv = sourceModel?.Cvv,
                BookingStatus = booking.Status,
                HasPaidPayment = booking.Payments.Any(p => p.PaymentStatus == "Paid"),
                HasPendingPayment = booking.Payments.Any(p => p.PaymentStatus == "Pending")
            };
        }

        private int GetCurrentUserId()
        {
            var claim = User.FindFirst("UserId");
            return claim != null ? int.Parse(claim.Value) : 0;
        }

        private static string BuildTransferContent(Booking booking)
        {
            return $"KH{booking.UserId}thanh toan thue xe{booking.VehicleId}";
        }

        private static string BuildPaymentNote(PaymentCreateViewModel model, string transferContent)
        {
            if (model.PaymentMethod is "Napas" or "CreditCard" or "MasterCard")
            {
                var holder = string.IsNullOrWhiteSpace(model.CardHolderName) ? "N/A" : model.CardHolderName.Trim();
                var number = string.IsNullOrWhiteSpace(model.CardNumber) ? "N/A" : model.CardNumber.Trim();
                return $"The gia lap - Chu the: {holder}; So the: {number}";
            }

            if (model.PaymentMethod == "BankTransfer")
                return transferContent;

            return "Thanh toan tien mat";
        }
    }
}
