using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VehicleRental.Data;
using VehicleRental.Models;

namespace VehicleRental.Controllers
{
    [Authorize]
    public class ChatController : Controller
    {
        private readonly AppDbContext _context;

        public ChatController(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var currentUserId = GetCurrentUserId();
            var supportUser = await _context.Users
                .Include(u => u.Role)
                .Where(u => u.IsActive && u.Role != null && (u.Role.RoleName == "Admin" || u.Role.RoleName == "Staff"))
                .OrderBy(u => u.UserId)
                .FirstOrDefaultAsync();

            if (supportUser == null)
            {
                TempData["Error"] = "Hien chua co nhan vien ho tro online.";
                return RedirectToAction("Index", "Home");
            }

            await MarkConversationAsRead(currentUserId, supportUser.UserId);
            var messages = await GetConversationMessages(currentUserId, supportUser.UserId);

            return View(new ChatConversationViewModel
            {
                CurrentUserId = currentUserId,
                SelectedUserId = supportUser.UserId,
                SelectedUserName = supportUser.FullName,
                IsAdminView = false,
                Messages = messages
            });
        }

        [Authorize(Roles = "Admin,Staff")]
        public async Task<IActionResult> AdminInbox(int? customerId)
        {
            ViewData["ActiveMenu"] = "chat";
            var adminId = GetCurrentUserId();

            var customers = await _context.Users
                .Include(u => u.Role)
                .Where(u => u.IsActive && u.Role != null && u.Role.RoleName == "Customer")
                .OrderByDescending(u => u.CreatedAt)
                .ToListAsync();

            if (!customers.Any())
            {
                return View(new ChatConversationViewModel
                {
                    CurrentUserId = adminId,
                    IsAdminView = true
                });
            }

            var selectedCustomerId = customerId ?? customers.First().UserId;
            var selectedCustomer = customers.FirstOrDefault(c => c.UserId == selectedCustomerId);
            if (selectedCustomer == null)
                selectedCustomer = customers.First();

            await MarkConversationAsRead(adminId, selectedCustomer.UserId);
            var messages = await GetConversationMessages(adminId, selectedCustomer.UserId);

            return View(new ChatConversationViewModel
            {
                CurrentUserId = adminId,
                SelectedUserId = selectedCustomer.UserId,
                SelectedUserName = selectedCustomer.FullName,
                IsAdminView = true,
                Customers = customers,
                Messages = messages
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Send(int receiverUserId, string content, bool adminView = false)
        {
            var senderId = GetCurrentUserId();
            if (string.IsNullOrWhiteSpace(content))
            {
                TempData["Error"] = "Tin nhan khong duoc de trong.";
                return adminView
                    ? RedirectToAction(nameof(AdminInbox), new { customerId = receiverUserId })
                    : RedirectToAction(nameof(Index));
            }

            var receiverExists = await _context.Users.AnyAsync(u => u.UserId == receiverUserId && u.IsActive);
            if (!receiverExists) return NotFound();

            var message = new ChatMessage
            {
                SenderUserId = senderId,
                ReceiverUserId = receiverUserId,
                Content = content.Trim(),
                IsRead = false
            };

            _context.ChatMessages.Add(message);
            await _context.SaveChangesAsync();

            return adminView
                ? RedirectToAction(nameof(AdminInbox), new { customerId = receiverUserId })
                : RedirectToAction(nameof(Index));
        }

        private async Task<List<ChatMessage>> GetConversationMessages(int currentUserId, int otherUserId)
        {
            return await _context.ChatMessages
                .Include(m => m.Sender)
                .Include(m => m.Receiver)
                .Where(m =>
                    (m.SenderUserId == currentUserId && m.ReceiverUserId == otherUserId) ||
                    (m.SenderUserId == otherUserId && m.ReceiverUserId == currentUserId))
                .OrderBy(m => m.SentAt)
                .ToListAsync();
        }

        private async Task MarkConversationAsRead(int currentUserId, int otherUserId)
        {
            var unreadMessages = await _context.ChatMessages
                .Where(m => m.SenderUserId == otherUserId && m.ReceiverUserId == currentUserId && !m.IsRead)
                .ToListAsync();

            foreach (var message in unreadMessages)
                message.IsRead = true;

            if (unreadMessages.Any())
                await _context.SaveChangesAsync();
        }

        private int GetCurrentUserId()
        {
            var claim = User.FindFirst("UserId");
            return claim != null ? int.Parse(claim.Value) : 0;
        }
    }
}
