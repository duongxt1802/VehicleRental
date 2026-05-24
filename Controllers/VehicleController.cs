using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VehicleRental.Data;
using VehicleRental.Models;

namespace VehicleRental.Controllers
{
    public class VehicleController : Controller
    {
        private readonly AppDbContext _context;

        public VehicleController(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index(VehicleSearchViewModel model)
        {
            var query = _context.Vehicles
                .Include(v => v.VehicleType)
                .Include(v => v.Brand)
                .Include(v => v.VehicleImages)
                .Include(v => v.Reviews)
                // Hiển thị cả xe đang thuê (Rented); chỉ ẩn xe bị admin tắt hiển thị (IsActive = false).
                .Where(v => v.IsActive)
                .AsQueryable();

            if (model.TypeId.HasValue)
                query = query.Where(v => v.TypeId == model.TypeId);

            if (model.BrandId.HasValue)
                query = query.Where(v => v.BrandId == model.BrandId);

            if (!string.IsNullOrEmpty(model.Keyword))
                query = query.Where(v => v.ModelName.Contains(model.Keyword) ||
                                         v.Brand!.BrandName.Contains(model.Keyword));

            if (model.MinPrice.HasValue)
                query = query.Where(v => v.PricePerDay >= model.MinPrice);

            if (model.MaxPrice.HasValue)
                query = query.Where(v => v.PricePerDay <= model.MaxPrice);

            if (!string.IsNullOrEmpty(model.FuelType))
                query = query.Where(v => v.FuelType == model.FuelType);

            if (!string.IsNullOrEmpty(model.Transmission))
                query = query.Where(v => v.Transmission == model.Transmission);

            query = model.SortBy switch
            {
                "price_desc" => query.OrderByDescending(v => v.PricePerDay),
                "name_asc"   => query.OrderBy(v => v.ModelName),
                "newest"     => query.OrderByDescending(v => v.CreatedAt),
                _            => query.OrderBy(v => v.PricePerDay)
            };

            model.Vehicles = await query.ToListAsync();
            model.VehicleTypes = await _context.VehicleTypes.ToListAsync();
            model.Brands = await _context.Brands.ToListAsync();

            return View(model);
        }

        public async Task<IActionResult> Details(int id)
        {
            var vehicle = await _context.Vehicles
                .Include(v => v.VehicleType)
                .Include(v => v.Brand)
                .Include(v => v.VehicleImages.OrderByDescending(i => i.IsPrimary).ThenBy(i => i.SortOrder).ThenBy(i => i.ImageId))
                .Include(v => v.Reviews).ThenInclude(r => r.User)
                .FirstOrDefaultAsync(v => v.VehicleId == id && v.IsActive);

            if (vehicle == null) return NotFound();

            var related = await _context.Vehicles
                .Include(v => v.Brand)
                .Include(v => v.VehicleImages)
                .Include(v => v.Reviews)
                .Where(v => v.TypeId == vehicle.TypeId && v.VehicleId != id && v.IsActive)
                .Take(4)
                .ToListAsync();

            ViewBag.RelatedVehicles = related;
            return View(vehicle);
        }
    }
}
