using Microsoft.EntityFrameworkCore;

namespace VehicleRental.Data
{
    internal static class BookingAvailabilityQueries
    {
        /// <summary>Đặt chồng ngày theo boundary ngày lịch: hai khoảng [start,end] giao nhau.</summary>
        public static Task<bool> HasOverlappingBookingAsync(
            AppDbContext db,
            int vehicleId,
            DateTime start,
            DateTime end,
            int? excludeBookingId = null)
        {
            var s = start.Date;
            var e = end.Date;

            var q = db.Bookings.Where(b =>
                b.VehicleId == vehicleId &&
                (b.Status == "Pending" || b.Status == "Confirmed" || b.Status == "Active") &&
                b.StartDate.Date <= e &&
                b.EndDate.Date >= s);

            if (excludeBookingId.HasValue)
                q = q.Where(b => b.BookingId != excludeBookingId.Value);

            return q.AnyAsync();
        }
    }
}
