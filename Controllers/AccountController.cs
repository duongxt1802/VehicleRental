using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using VehicleRental.Data;
using VehicleRental.Models;

namespace VehicleRental.Controllers
{
    public class AccountController : Controller
    {
        private readonly AppDbContext _context;
        private const string RegisterVerificationSessionKey = "RegisterVerificationCode";
        private const string ResetVerificationSessionKey = "ResetVerificationCode";

        public AccountController(AppDbContext context)
        {
            _context = context;
        }

        public IActionResult Login(string? returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated == true)
                return RedirectToAction("Index", "Home");
            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
        {
            if (!ModelState.IsValid) return View(model);

            var hashed = HashPassword(model.Password);
            var user = await _context.Users
                .Include(u => u.Role)
                .FirstOrDefaultAsync(u => u.Email == model.Email && u.Password == hashed && u.IsActive);

            if (user == null)
            {
                ModelState.AddModelError("", "Email hoặc mật khẩu không đúng.");
                return View(model);
            }

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.Name, user.FullName),
                new Claim(ClaimTypes.Email, user.Email),
                new Claim("UserId", user.UserId.ToString()),
                new Claim(ClaimTypes.Role, user.Role!.RoleName)
            };

            var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var authProperties = new AuthenticationProperties
            {
                IsPersistent = model.RememberMe,
                ExpiresUtc = DateTimeOffset.UtcNow.AddDays(7)
            };

            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(claimsIdentity), authProperties);

            TempData["Success"] = $"Chao mung, {user.FullName}!";

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);

            if (user.Role.RoleName == "Admin" || user.Role.RoleName == "Staff")
                return RedirectToAction("Index", "Admin");

            return RedirectToAction("Index", "Home");
        }

        public IActionResult Register()
        {
            SetVerificationCode(RegisterVerificationSessionKey);
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid)
            {
                SetVerificationCode(RegisterVerificationSessionKey);
                return View(model);
            }

            if (!VerifyCode(RegisterVerificationSessionKey, model.VerificationCode))
            {
                ModelState.AddModelError("VerificationCode", "Mã xác thực không đúng.");
                SetVerificationCode(RegisterVerificationSessionKey);
                return View(model);
            }

            if (await _context.Users.AnyAsync(u => u.Email == model.Email))
            {
                ModelState.AddModelError("Email", "Email này đã được sử dụng.");
                SetVerificationCode(RegisterVerificationSessionKey);
                return View(model);
            }

            var customerRole = await _context.Roles.FirstOrDefaultAsync(r => r.RoleName == "Customer");
            if (customerRole == null) return StatusCode(500);

            var user = new User
            {
                RoleId = customerRole.RoleId,
                FullName = model.FullName,
                Email = model.Email,
                Phone = model.Phone,
                Password = HashPassword(model.Password),
                Address = model.Address,
                LicenseNo = model.LicenseNo,
                IsActive = true
            };

            _context.Users.Add(user);
            await _context.SaveChangesAsync();
            HttpContext.Session.Remove(RegisterVerificationSessionKey);

            TempData["Success"] = "Đăng ký thành công! Vui lòng đăng nhập.";
            return RedirectToAction("Login");
        }

        public IActionResult ResetPassword()
        {
            SetVerificationCode(ResetVerificationSessionKey);
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(ResetPasswordViewModel model)
        {
            if (!ModelState.IsValid)
            {
                SetVerificationCode(ResetVerificationSessionKey);
                return View(model);
            }

            if (!VerifyCode(ResetVerificationSessionKey, model.VerificationCode))
            {
                ModelState.AddModelError("VerificationCode", "Mã xác thực không đúng.");
                SetVerificationCode(ResetVerificationSessionKey);
                return View(model);
            }

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == model.Email && u.IsActive);
            if (user == null)
            {
                ModelState.AddModelError("Email", "Không tìm thấy tài khoản với Email này.");
                SetVerificationCode(ResetVerificationSessionKey);
                return View(model);
            }

            user.Password = HashPassword(model.NewPassword);
            user.UpdatedAt = DateTime.Now;
            await _context.SaveChangesAsync();
            HttpContext.Session.Remove(ResetVerificationSessionKey);

            TempData["Success"] = "Đặt lại mật khẩu thành công. Vui lòng đăng nhập lại.";
            return RedirectToAction("Login");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            TempData["Success"] = "Đã đăng xuất thành công.";
            return RedirectToAction("Index", "Home");
        }

        public IActionResult AccessDenied() => View();

        private static string HashPassword(string password)
        {
            using var sha = SHA256.Create();
            var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(password + "VehicleRental_Salt_2024"));
            return Convert.ToBase64String(bytes);
        }

        private void SetVerificationCode(string sessionKey)
        {
            var code = RandomNumberGenerator.GetInt32(100000, 999999).ToString();
            HttpContext.Session.SetString(sessionKey, code);
            ViewBag.VerificationCode = code;
        }

        private bool VerifyCode(string sessionKey, string? inputCode)
        {
            var savedCode = HttpContext.Session.GetString(sessionKey);
            return !string.IsNullOrWhiteSpace(savedCode)
                   && string.Equals(savedCode, inputCode?.Trim(), StringComparison.Ordinal);
        }
    }
}
