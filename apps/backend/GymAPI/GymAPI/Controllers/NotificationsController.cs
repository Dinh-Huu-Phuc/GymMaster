using System.Security.Claims;
using GymAPI.Data;
using GymAPI.DTOs;
using GymAPI.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GymAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class NotificationsController : ControllerBase
    {
        private readonly GymDbContext _context;

        public NotificationsController(GymDbContext context)
        {
            _context = context;
        }

        private int GetCurrentUserId()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            return int.Parse(userIdClaim ?? "0");
        }

        // GET: api/Notifications
        [HttpGet]
        public async Task<ActionResult<List<NotificationDto>>> GetNotifications()
        {
            var userId = GetCurrentUserId();

            var notifications = await _context
                .Notifications.Where(n => n.UserId == userId)
                .OrderByDescending(n => n.CreatedAt)
                .Take(50)
                .Select(n => new NotificationDto
                {
                    Id = n.Id,
                    UserId = n.UserId,
                    Type = n.Type,
                    Title = n.Title,
                    Message = n.Message,
                    Link = n.Link,
                    IsRead = n.IsRead,
                    CreatedAt = n.CreatedAt,
                    RelatedPostId = n.RelatedPostId,
                    RelatedCommentId = n.RelatedCommentId,
                    RelatedDiscountId = n.RelatedDiscountId,
                    ActorName = n.ActorName,
                    ActorAvatarUrl = n.ActorAvatarUrl,
                })
                .ToListAsync();

            return Ok(notifications);
        }

        // GET: api/Notifications/unread
        [HttpGet("unread")]
        public async Task<ActionResult<List<NotificationDto>>> GetUnreadNotifications()
        {
            var userId = GetCurrentUserId();

            var notifications = await _context
                .Notifications.Where(n => n.UserId == userId && !n.IsRead)
                .OrderByDescending(n => n.CreatedAt)
                .Take(20)
                .Select(n => new NotificationDto
                {
                    Id = n.Id,
                    UserId = n.UserId,
                    Type = n.Type,
                    Title = n.Title,
                    Message = n.Message,
                    Link = n.Link,
                    IsRead = n.IsRead,
                    CreatedAt = n.CreatedAt,
                    RelatedPostId = n.RelatedPostId,
                    RelatedCommentId = n.RelatedCommentId,
                    RelatedDiscountId = n.RelatedDiscountId,
                    ActorName = n.ActorName,
                    ActorAvatarUrl = n.ActorAvatarUrl,
                })
                .ToListAsync();

            return Ok(notifications);
        }

        // GET: api/Notifications/summary
        [HttpGet("summary")]
        public async Task<ActionResult<NotificationSummaryDto>> GetSummary()
        {
            var userId = GetCurrentUserId();

            var totalCount = await _context
                .Notifications.Where(n => n.UserId == userId)
                .CountAsync();

            var unreadCount = await _context
                .Notifications.Where(n => n.UserId == userId && !n.IsRead)
                .CountAsync();

            var recentNotifications = await _context
                .Notifications.Where(n => n.UserId == userId)
                .OrderByDescending(n => n.CreatedAt)
                .Take(10)
                .Select(n => new NotificationDto
                {
                    Id = n.Id,
                    UserId = n.UserId,
                    Type = n.Type,
                    Title = n.Title,
                    Message = n.Message,
                    Link = n.Link,
                    IsRead = n.IsRead,
                    CreatedAt = n.CreatedAt,
                    RelatedPostId = n.RelatedPostId,
                    RelatedCommentId = n.RelatedCommentId,
                    RelatedDiscountId = n.RelatedDiscountId,
                    ActorName = n.ActorName,
                    ActorAvatarUrl = n.ActorAvatarUrl,
                })
                .ToListAsync();

            return Ok(
                new NotificationSummaryDto
                {
                    TotalCount = totalCount,
                    UnreadCount = unreadCount,
                    Notifications = recentNotifications,
                }
            );
        }

        // POST: api/Notifications/mark-read
        [HttpPost("mark-read")]
        public async Task<IActionResult> MarkAsRead([FromBody] MarkAsReadDto dto)
        {
            var userId = GetCurrentUserId();

            var notifications = await _context
                .Notifications.Where(n => n.UserId == userId && dto.NotificationIds.Contains(n.Id))
                .ToListAsync();

            foreach (var notification in notifications)
            {
                notification.IsRead = true;
            }

            await _context.SaveChangesAsync();

            return Ok(
                new { message = "Notifications marked as read", count = notifications.Count }
            );
        }

        // POST: api/Notifications/mark-all-read
        [HttpPost("mark-all-read")]
        public async Task<IActionResult> MarkAllAsRead()
        {
            var userId = GetCurrentUserId();

            var notifications = await _context
                .Notifications.Where(n => n.UserId == userId && !n.IsRead)
                .ToListAsync();

            foreach (var notification in notifications)
            {
                notification.IsRead = true;
            }

            await _context.SaveChangesAsync();

            return Ok(
                new { message = "All notifications marked as read", count = notifications.Count }
            );
        }

        // DELETE: api/Notifications/{id}
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteNotification(int id)
        {
            var userId = GetCurrentUserId();

            var notification = await _context.Notifications.FirstOrDefaultAsync(n =>
                n.Id == id && n.UserId == userId
            );

            if (notification == null)
            {
                return NotFound();
            }

            _context.Notifications.Remove(notification);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Notification deleted" });
        }

        // POST: api/Notifications/test (for testing only)
        [HttpPost("test")]
        public async Task<IActionResult> CreateTestNotification()
        {
            var userId = GetCurrentUserId();

            var notification = new Notification
            {
                UserId = userId,
                Type = "system",
                Title = "Thông báo test",
                Message = "Đây là thông báo test từ hệ thống",
                IsRead = false,
                CreatedAt = DateTime.UtcNow,
            };

            _context.Notifications.Add(notification);
            await _context.SaveChangesAsync();

            return Ok(
                new { message = "Test notification created", notificationId = notification.Id }
            );
        }
    }
}
