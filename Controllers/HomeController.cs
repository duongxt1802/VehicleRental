using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VehicleRental.Data;
using VehicleRental.Models;

namespace VehicleRental.Controllers
{
    public class HomeController : Controller
    {
        private readonly AppDbContext _context;

        public HomeController(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var featuredVehicles = await _context.Vehicles
                .Include(v => v.VehicleType)
                .Include(v => v.Brand)
                .Include(v => v.VehicleImages)
                .Include(v => v.Reviews)
                .Where(v => v.IsActive)
                .OrderByDescending(v => v.CreatedAt)
                .Take(8)
                .ToListAsync();

            var vehicleTypes = await _context.VehicleTypes
                .Include(t => t.Vehicles.Where(v => v.IsActive))
                .ToListAsync();

            var totalVehicles = await _context.Vehicles.CountAsync(v => v.IsActive);
            var totalBookings = await _context.Bookings.CountAsync();
            var totalCustomers = await _context.Users.CountAsync(u => u.RoleId == 3);

            var reviews = await _context.Reviews
                .Include(r => r.User)
                .Include(r => r.Vehicle)
                .Where(r => r.IsPublished)
                .OrderByDescending(r => r.CreatedAt)
                .Take(6)
                .ToListAsync();

            ViewBag.FeaturedVehicles = featuredVehicles;
            ViewBag.VehicleTypes = vehicleTypes;
            ViewBag.TotalVehicles = totalVehicles;
            ViewBag.TotalBookings = totalBookings;
            ViewBag.TotalCustomers = totalCustomers;
            ViewBag.Reviews = reviews;

            return View();
        }

        public IActionResult About() => View();

        public IActionResult Contact() => View();

        [HttpPost]
        public async Task<IActionResult> Contact(Contact contact)
        {
            if (ModelState.IsValid)
            {
                _context.Contacts.Add(contact);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Cam on ban da lien he! Chung toi se phan hoi som.";
                return RedirectToAction(nameof(Contact));
            }
            return View(contact);
        }

        public IActionResult Privacy() => View();

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error() => View();
    }
}
