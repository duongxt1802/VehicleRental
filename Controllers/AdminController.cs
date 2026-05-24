using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VehicleRental.Data;
using VehicleRental.Models;

namespace VehicleRental.Controllers
{
    [Authorize(Roles = "Admin,Staff")]
    public class AdminController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IWebHostEnvironment _env;

        private static readonly HashSet<string> AllowedVehicleImageMimeTypes =
            new(StringComparer.OrdinalIgnoreCase)
            {
                "image/jpeg", "image/jpg", "image/pjpeg", "image/png", "image/x-png"
            };

        public AdminController(AppDbContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        public async Task<IActionResult> Index()
        {
            var now = DateTime.Now;
            var firstDayOfMonth = new DateTime(now.Year, now.Month, 1);
            var firstDayOfChartRange = firstDayOfMonth.AddMonths(-5);
            var paidPayments = await _context.Payments
                .Where(p => p.PaymentStatus == "Paid" && p.PaidAt.HasValue && p.PaidAt.Value >= firstDayOfChartRange)
                .ToListAsync();

            var monthStarts = Enumerable.Range(0, 6)
                .Select(offset => firstDayOfChartRange.AddMonths(offset))
                .ToList();

            var chartLabels = monthStarts
                .Select(d => $"{d.Month:00}/{d.Year}")
                .ToList();

            var chartValues = monthStarts
                .Select(d =>
                    paidPayments
                        .Where(p => p.PaidAt!.Value.Year == d.Year && p.PaidAt.Value.Month == d.Month)
                        .Sum(p => p.Amount))
                .ToList();

            var model = new DashboardViewModel
            {
                TotalVehicles = await _context.Vehicles.CountAsync(v => v.IsActive),
                AvailableVehicles = await _context.Vehicles.CountAsync(v => v.IsActive && v.Status == "Available"),
                TotalBookings = await _context.Bookings.CountAsync(),
                PendingBookings = await _context.Bookings.CountAsync(b => b.Status == "Pending"),
                ActiveBookings = await _context.Bookings.CountAsync(b => b.Status == "Active"),
                TotalCustomers = await _context.Users.CountAsync(u => u.RoleId == 3 && u.IsActive),
                TotalRevenue = await _context.Payments.Where(p => p.PaymentStatus == "Paid").SumAsync(p => p.Amount),
                MonthlyRevenue = await _context.Payments.Where(p => p.PaymentStatus == "Paid" && p.PaidAt >= firstDayOfMonth).SumAsync(p => p.Amount),
                RecentBookings = await _context.Bookings
                                        .Include(b => b.User)
                                        .Include(b => b.Vehicle).ThenInclude(v => v!.Brand)
                                        .OrderByDescending(b => b.CreatedAt)
                                        .Take(10).ToListAsync(),
                RevenueChartLabels = chartLabels,
                RevenueChartValues = chartValues,
                RecentTransactions = await _context.Payments
                    .Include(p => p.Booking).ThenInclude(b => b!.User)
                    .OrderByDescending(p => p.PaidAt ?? DateTime.MinValue)
                    .ThenByDescending(p => p.PaymentId)
                    .Take(10)
                    .ToListAsync()
            };

            return View(model);
        }

        public async Task<IActionResult> Transactions()
        {
            ViewData["ActiveMenu"] = "transactions";
            var payments = await _context.Payments
                .Include(p => p.Booking).ThenInclude(b => b!.User)
                .Include(p => p.Booking).ThenInclude(b => b!.Vehicle).ThenInclude(v => v!.Brand)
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

        // ===== VEHICLES =====
        // ===== VEHICLES =====

        public async Task<IActionResult> Vehicles(string? status, int? typeId)
        {
            var query = _context.Vehicles
                .Include(v => v.VehicleType)
                .Include(v => v.Brand)
                .Include(v => v.VehicleImages)
                .Include(v => v.Reviews)
                .AsQueryable();

            if (!string.IsNullOrEmpty(status))
                query = query.Where(v => v.Status == status);

            if (typeId.HasValue)
                query = query.Where(v => v.TypeId == typeId);

            ViewBag.VehicleTypes = await _context.VehicleTypes.ToListAsync();
            ViewBag.CurrentStatus = status;

            return View(await query.OrderByDescending(v => v.CreatedAt).ToListAsync());
        }

        // GET
        public async Task<IActionResult> VehicleCreate()
        {
            ViewBag.VehicleTypes = await _context.VehicleTypes.ToListAsync();
            ViewBag.Brands = await _context.Brands.ToListAsync();
            return View();
        }

        // POST
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> VehicleCreate(Vehicle vehicle, List<IFormFile>? images)
        {
            if (await _context.Vehicles.AnyAsync(v => v.LicensePlate == vehicle.LicensePlate))
                ModelState.AddModelError(nameof(vehicle.LicensePlate), "Biển số xe đã tồn tại trong hệ thống.");

            var nonEmptyFiles = images?.Where(f => f.Length > 0).ToList() ?? new List<IFormFile>();
            foreach (var f in nonEmptyFiles)
            {
                if (!TryGetVehicleImageSaveExtension(f, out _))
                    ModelState.AddModelError("", $"Ảnh \"{Path.GetFileName(f.FileName)}\" chỉ được phép JPG hoặc PNG.");
            }

            if (!ModelState.IsValid)
            {
                ViewBag.VehicleTypes = await _context.VehicleTypes.ToListAsync();
                ViewBag.Brands = await _context.Brands.ToListAsync();
                return View(vehicle);
            }

            vehicle.CreatedAt = DateTime.Now;
            vehicle.IsActive = true;

            _context.Vehicles.Add(vehicle);
            await _context.SaveChangesAsync();

            string? firstSavedUrl = null;
            if (nonEmptyFiles.Count > 0)
            {
                int sortOrder = 0;
                var folderPath = Path.Combine(_env.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot"), "images");
                Directory.CreateDirectory(folderPath);

                foreach (var file in nonEmptyFiles)
                {
                    if (!TryGetVehicleImageSaveExtension(file, out var extWithDot))
                        continue;

                    var fileName = Guid.NewGuid() + extWithDot;
                    var path = Path.Combine(folderPath, fileName);

                    await using (var stream = new FileStream(path, FileMode.Create))
                        await file.CopyToAsync(stream);

                    var publicUrl = "/images/" + fileName;
                    if (sortOrder == 0)
                        firstSavedUrl = publicUrl;

                    _context.VehicleImages.Add(new VehicleImage
                    {
                        VehicleId = vehicle.VehicleId,
                        ImageUrl = publicUrl,
                        IsPrimary = sortOrder == 0,
                        SortOrder = sortOrder++
                    });
                }

                await _context.SaveChangesAsync();

                if (!string.IsNullOrEmpty(firstSavedUrl))
                    vehicle.ThumbnailUrl = firstSavedUrl;
                await _context.SaveChangesAsync();
            }

            TempData["Success"] = "Thêm xe thành công!";
            return RedirectToAction("Vehicles");
        }

        // EDIT
        public async Task<IActionResult> VehicleEdit(int id)
        {
            var vehicle = await _context.Vehicles
                .Include(v => v.VehicleImages.OrderByDescending(i => i.IsPrimary).ThenBy(i => i.SortOrder))
                .FirstOrDefaultAsync(v => v.VehicleId == id);
            if (vehicle == null) return NotFound();

            ViewBag.VehicleTypes = await _context.VehicleTypes.ToListAsync();
            ViewBag.Brands = await _context.Brands.ToListAsync();

            return View(vehicle);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> VehicleEdit(Vehicle vehicle, List<IFormFile>? images)
        {
            var existing = await _context.Vehicles
                .Include(v => v.VehicleImages)
                .FirstOrDefaultAsync(v => v.VehicleId == vehicle.VehicleId);

            if (existing == null) return NotFound();

            var nonEmptyFiles = images?.Where(f => f.Length > 0).ToList() ?? new List<IFormFile>();
            foreach (var f in nonEmptyFiles)
            {
                if (!TryGetVehicleImageSaveExtension(f, out _))
                    ModelState.AddModelError("", $"Ảnh \"{Path.GetFileName(f.FileName)}\" chỉ được phép JPG hoặc PNG.");
            }

            if (await _context.Vehicles.AnyAsync(v =>
                    v.VehicleId != vehicle.VehicleId && v.LicensePlate == vehicle.LicensePlate))
                ModelState.AddModelError(nameof(vehicle.LicensePlate), "Biển số xe đã tồn tại trong hệ thống.");

            if (!ModelState.IsValid)
            {
                ViewBag.VehicleTypes = await _context.VehicleTypes.ToListAsync();
                ViewBag.Brands = await _context.Brands.ToListAsync();
                existing.TypeId = vehicle.TypeId;
                existing.BrandId = vehicle.BrandId;
                existing.ModelName = vehicle.ModelName;
                existing.LicensePlate = vehicle.LicensePlate;
                existing.Year = vehicle.Year;
                existing.Color = vehicle.Color;
                existing.Seats = vehicle.Seats;
                existing.FuelType = vehicle.FuelType;
                existing.Transmission = vehicle.Transmission;
                existing.PricePerDay = vehicle.PricePerDay;
                existing.PricePerHour = vehicle.PricePerHour;
                existing.Description = vehicle.Description;
                existing.ThumbnailUrl = vehicle.ThumbnailUrl;
                existing.Status = vehicle.Status;
                existing.Mileage = vehicle.Mileage;
                existing.IsActive = vehicle.IsActive;
                return View(existing);
            }

            existing.TypeId = vehicle.TypeId;
            existing.BrandId = vehicle.BrandId;
            existing.ModelName = vehicle.ModelName;
            existing.LicensePlate = vehicle.LicensePlate;
            existing.Year = vehicle.Year;
            existing.Color = vehicle.Color;
            existing.Seats = vehicle.Seats;
            existing.FuelType = vehicle.FuelType;
            existing.Transmission = vehicle.Transmission;
            existing.PricePerDay = vehicle.PricePerDay;
            existing.PricePerHour = vehicle.PricePerHour;
            existing.Description = vehicle.Description;
            existing.ThumbnailUrl = vehicle.ThumbnailUrl;
            existing.Status = vehicle.Status;
            existing.Mileage = vehicle.Mileage;
            existing.IsActive = vehicle.IsActive;

            if (nonEmptyFiles.Count > 0)
            {
                var folderPath = Path.Combine(_env.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot"), "images");
                Directory.CreateDirectory(folderPath);

                var hadImagesBeforeUpload = existing.VehicleImages.Any();
                var sortOrder = hadImagesBeforeUpload ? existing.VehicleImages.Max(i => i.SortOrder) + 1 : 0;
                var isFirstNewFile = true;

                foreach (var file in nonEmptyFiles)
                {
                    if (!TryGetVehicleImageSaveExtension(file, out var extWithDot))
                        continue;

                    var fileName = Guid.NewGuid() + extWithDot;
                    var physicalPath = Path.Combine(folderPath, fileName);

                    await using (var stream = new FileStream(physicalPath, FileMode.Create))
                        await file.CopyToAsync(stream);

                    var publicUrl = "/images/" + fileName;
                    var markPrimary = !hadImagesBeforeUpload && isFirstNewFile;

                    if (markPrimary)
                    {
                        foreach (var i in existing.VehicleImages)
                            i.IsPrimary = false;
                        if (string.IsNullOrWhiteSpace(existing.ThumbnailUrl))
                            existing.ThumbnailUrl = publicUrl;
                    }

                    _context.VehicleImages.Add(new VehicleImage
                    {
                        VehicleId = existing.VehicleId,
                        ImageUrl = publicUrl,
                        IsPrimary = markPrimary,
                        SortOrder = sortOrder++
                    });

                    isFirstNewFile = false;
                    hadImagesBeforeUpload = true;
                }
            }

            await _context.SaveChangesAsync();

            if (string.IsNullOrWhiteSpace(existing.ThumbnailUrl))
            {
                var primary = await _context.VehicleImages
                    .Where(i => i.VehicleId == existing.VehicleId)
                    .OrderByDescending(i => i.IsPrimary)
                    .ThenBy(i => i.SortOrder)
                    .FirstOrDefaultAsync();
                if (primary != null)
                {
                    existing.ThumbnailUrl = primary.ImageUrl;
                    await _context.SaveChangesAsync();
                }
            }

            TempData["Success"] = "Cập nhật xe thành công!";
            return RedirectToAction("Vehicles");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> VehicleDelete(int id)
        {
            var vehicle = await _context.Vehicles
                .Include(v => v.VehicleImages)
                .Include(v => v.Bookings)
                .FirstOrDefaultAsync(v => v.VehicleId == id);

            if (vehicle == null)
            {
                TempData["Error"] = "Không tìm thấy phương tiện.";
                return RedirectToAction(nameof(Vehicles));
            }

            if (vehicle.Bookings.Any())
            {
                TempData["Error"] = "Không thể xóa xe đã có lịch sử đặt thuê. Bạn có thể chuyển trạng thái xe sang \"Ngừng hoạt động\".";
                return RedirectToAction(nameof(Vehicles));
            }

            var reviews = await _context.Reviews.Where(r => r.VehicleId == id).ToListAsync();
            _context.Reviews.RemoveRange(reviews);

            foreach (var img in vehicle.VehicleImages)
                TryDeleteWwwRootFile(img.ImageUrl);

            TryDeleteWwwRootFile(vehicle.ThumbnailUrl);

            _context.Vehicles.Remove(vehicle);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Đã xóa phương tiện khỏi hệ thống.";
            return RedirectToAction(nameof(Vehicles));
        }

        // ===== TOGGLE STATUS =====
        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> ToggleVehicleStatus(int id)
        {
            var vehicle = await _context.Vehicles.FindAsync(id);
            if (vehicle == null) return NotFound();

            vehicle.IsActive = !vehicle.IsActive;
            await _context.SaveChangesAsync();

            return Json(new { success = true, isActive = vehicle.IsActive });
        }
    

        // ===== BOOKINGS =====
        public async Task<IActionResult> Bookings(string? status)
        {
            var query = _context.Bookings
                .Include(b => b.User)
                .Include(b => b.Vehicle).ThenInclude(v => v!.Brand)
                .Include(b => b.Payments)
                .AsQueryable();

            if (!string.IsNullOrEmpty(status))
                query = query.Where(b => b.Status == status);

            ViewBag.CurrentStatus = status;
            return View(await query.OrderByDescending(b => b.CreatedAt).ToListAsync());
        }

        public async Task<IActionResult> BookingDetails(int id)
        {
            var booking = await _context.Bookings
                .Include(b => b.User)
                .Include(b => b.Vehicle).ThenInclude(v => v!.VehicleType)
                .Include(b => b.Vehicle).ThenInclude(v => v!.Brand)
                .Include(b => b.Promotion)
                .Include(b => b.Payments)
                .Include(b => b.Reviews)
                .FirstOrDefaultAsync(b => b.BookingId == id);

            if (booking == null) return NotFound();
            return View(booking);
        }

        [HttpPost]
        public async Task<IActionResult> UpdateBookingStatus(int id, string status)
        {
            var booking = await _context.Bookings
                .Include(b => b.Vehicle)
                .FirstOrDefaultAsync(b => b.BookingId == id);

            if (booking == null) return NotFound();

            var oldStatus = booking.Status;
            booking.Status = status;
            booking.UpdatedAt = DateTime.Now;

            if (status == "Confirmed")
            {
                booking.ConfirmedAt = DateTime.Now;
                if (booking.Vehicle != null)
                    booking.Vehicle.Status = "Rented";
            }
            else if (status == "Completed")
            {
                if (booking.Vehicle != null)
                    booking.Vehicle.Status = "Available";
            }
            else if (status == "Cancelled")
            {
                booking.CancelledAt = DateTime.Now;
                if (booking.Vehicle != null)
                    booking.Vehicle.Status = "Available";
            }

            await _context.SaveChangesAsync();
            TempData["Success"] = $"Cập nhật trạng thái đơn hàng #{id} thành công.";
            return RedirectToAction("BookingDetails", new { id });
        }

        // ===== CUSTOMERS =====
        public async Task<IActionResult> Customers()
        {
            var customers = await _context.Users
                .Include(u => u.Role)
                .Include(u => u.Bookings)
                .Where(u => u.RoleId == 3)
                .OrderByDescending(u => u.CreatedAt)
                .ToListAsync();
            return View(customers);
        }

        // ===== PROMOTIONS =====
        public async Task<IActionResult> Promotions()
        {
            ViewData["ActiveMenu"] = "promotions";
            var list = await _context.Promotions.OrderByDescending(p => p.StartDate).ToListAsync();
            return View(list);
        }

        public IActionResult PromotionCreate()
        {
            ViewData["ActiveMenu"] = "promotions";
            var model = new PromotionFormViewModel
            {
                StartDate = DateTime.Today,
                EndDate = DateTime.Today.AddMonths(1),
                DiscountType = "Percent",
                DiscountValue = 10,
                MinOrderValue = 0,
                IsActive = true
            };
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> PromotionCreate(PromotionFormViewModel model)
        {
            if (model.EndDate < model.StartDate)
                ModelState.AddModelError(nameof(model.EndDate), "Ngày kết thúc phải sau ngày bắt đầu.");

            var codeUpper = model.PromoCode.Trim().ToUpperInvariant();
            if (await _context.Promotions.AnyAsync(p => p.PromoCode == codeUpper))
                ModelState.AddModelError(nameof(model.PromoCode), "Mã khuyến mại đã tồn tại.");

            ValidatePromotionBusinessRules(model);

            if (!ModelState.IsValid)
            {
                ViewData["ActiveMenu"] = "promotions";
                return View(model);
            }

            var entity = new Promotion
            {
                PromoCode = codeUpper,
                Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim(),
                DiscountType = model.DiscountType,
                DiscountValue = model.DiscountValue,
                MinOrderValue = model.MinOrderValue,
                MaxDiscount = model.MaxDiscount,
                UsageLimit = model.UsageLimit,
                UsedCount = 0,
                StartDate = model.StartDate.Date,
                EndDate = model.EndDate.Date.AddDays(1).AddTicks(-1),
                IsActive = model.IsActive
            };

            _context.Promotions.Add(entity);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Thêm khuyến mãi thành công";
            return RedirectToAction(nameof(Promotions));
        }

        public async Task<IActionResult> PromotionEdit(int id)
        {
            var p = await _context.Promotions.FindAsync(id);
            if (p == null) return NotFound();
            ViewData["ActiveMenu"] = "promotions";
            var model = new PromotionFormViewModel
            {
                PromoId = p.PromoId,
                PromoCode = p.PromoCode,
                Description = p.Description,
                DiscountType = p.DiscountType,
                DiscountValue = p.DiscountValue,
                MinOrderValue = p.MinOrderValue,
                MaxDiscount = p.MaxDiscount,
                UsageLimit = p.UsageLimit,
                UsedCount = p.UsedCount,
                StartDate = p.StartDate,
                EndDate = p.EndDate,
                IsActive = p.IsActive
            };
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> PromotionEdit(int id, PromotionFormViewModel model)
        {
            if (id != model.PromoId) return BadRequest();

            var entity = await _context.Promotions.FindAsync(id);
            if (entity == null) return NotFound();

            if (model.EndDate < model.StartDate)
                ModelState.AddModelError(nameof(model.EndDate), "Ngày kết thúc phải sau ngày bắt đâu.");

            var codeUpper = model.PromoCode.Trim().ToUpperInvariant();
            if (await _context.Promotions.AnyAsync(p => p.PromoCode == codeUpper && p.PromoId != id))
                ModelState.AddModelError(nameof(model.PromoCode), "Mã khuyến mãi đã tồn tại.");

            ValidatePromotionBusinessRules(model);

            if (!ModelState.IsValid)
            {
                ViewData["ActiveMenu"] = "promotions";
                model.UsedCount = entity.UsedCount;
                return View(model);
            }

            entity.PromoCode = codeUpper;
            entity.Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim();
            entity.DiscountType = model.DiscountType;
            entity.DiscountValue = model.DiscountValue;
            entity.MinOrderValue = model.MinOrderValue;
            entity.MaxDiscount = model.MaxDiscount;
            entity.UsageLimit = model.UsageLimit;
            entity.StartDate = model.StartDate.Date;
            entity.EndDate = model.EndDate.Date.AddDays(1).AddTicks(-1);
            entity.IsActive = model.IsActive;

            await _context.SaveChangesAsync();
            TempData["Success"] = "Cập nhật khuyến mại thành côngg";
            return RedirectToAction(nameof(Promotions));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> PromotionDelete(int id)
        {
            var entity = await _context.Promotions.FindAsync(id);
            if (entity == null) return NotFound();

            _context.Promotions.Remove(entity);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Đã xóa khuyến mại.";
            return RedirectToAction(nameof(Promotions));
        }

        private bool TryGetVehicleImageSaveExtension(IFormFile file, out string extWithDot)
        {
            extWithDot = "";
            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (ext == ".jpeg")
                ext = ".jpg";

            if (ext is not (".jpg" or ".png"))
                return false;

            var mime = (file.ContentType ?? "").Trim();
            if (!string.IsNullOrEmpty(mime) && !AllowedVehicleImageMimeTypes.Contains(mime))
                return false;

            extWithDot = ext;
            return true;
        }

        private void TryDeleteWwwRootFile(string? url)
        {
            if (string.IsNullOrWhiteSpace(url)) return;
            var u = url.Trim();
            if (!u.StartsWith("/images/", StringComparison.OrdinalIgnoreCase)) return;

            var relative = u.TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
            var root = _env.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
            var full = Path.Combine(root, relative);
            try
            {
                if (System.IO.File.Exists(full))
                    System.IO.File.Delete(full);
            }
            catch
            {
                // Bỏ qua nếu file đang bị khóa hoặc không tồn tại
            }
        }

        private void ValidatePromotionBusinessRules(PromotionFormViewModel model)
        {
            if (model.DiscountValue <= 0)
                ModelState.AddModelError(nameof(model.DiscountValue), "Giá trị phải giảm cần lớn hơn 0.");

            if (model.DiscountType == "Percent" && model.DiscountValue > 100)
                ModelState.AddModelError(nameof(model.DiscountValue), "Giảm theo phần trăm không được vượt quá  100.");

            if (model.MinOrderValue < 0)
                ModelState.AddModelError(nameof(model.MinOrderValue), "Đơn tối thiểu không âm.");

            if (model.MaxDiscount.HasValue && model.MaxDiscount.Value < 0)
                ModelState.AddModelError(nameof(model.MaxDiscount), "Giam tối đa không âm.");

            if (model.UsageLimit.HasValue && model.UsageLimit.Value < 1)
                ModelState.AddModelError(nameof(model.UsageLimit), "Giới hạn lượt dùng phải >= 1 hoặc để trống.");
        }
    }
}
