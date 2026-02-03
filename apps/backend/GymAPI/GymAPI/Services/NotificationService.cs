using Microsoft.AspNetCore.SignalR;
using GymAPI.Hubs;
using GymAPI.Data;
using GymAPI.Models;
using GymAPI.DTOs;
using Microsoft.EntityFrameworkCore;

namespace GymAPI.Services
{
    public interface INotificationService
    {
        Task SendNotificationToUser(int userId, string type, string title, string message, string? link = null, int? relatedPostId = null, int? relatedCommentId = null, string? actorName = null, string? actorAvatarUrl = null);
        Task SendNotificationToAdmins(string type, string title, string message, string? link = null, int? relatedPostId = null, string? actorName = null, string? actorAvatarUrl = null);
        Task SendNotificationToStaff(int staffId, string type, string title, string message, string? link = null, string? actorName = null, string? actorAvatarUrl = null);
        Task BroadcastNotification(string type, string title, string message);
        
        // Post notifications
        Task CreatePostPendingNotificationAsync(int postId, int authorUserId);
        Task CreatePostApprovedNotificationAsync(int postId, int authorUserId);
        Task CreatePostRejectedNotificationAsync(int postId, int authorUserId, string? reason = null);
        
        // Order & PT notifications
        Task CreateOrderNotificationAsync(int orderId, int userId);
        Task CreatePTBookingNotificationAsync(int bookingId, int userId);
        Task CreatePTBookingNotificationForTrainerAsync(int bookingId);
        Task CreatePTRatingNotificationForTrainerAsync(int ratingId);
        
        // Social notifications
        Task CreateLikeNotificationAsync(int postId, int actorUserId);
        Task CreateCommentNotificationAsync(int postId, int commentId, int actorUserId);
        Task CreateReplyNotificationAsync(int commentId, int replyId, int actorUserId);
        
        // System notifications
        Task CreateDiscountNotificationAsync(int userId, string discountCode, int discountPercent);
        Task CreateSystemNotificationAsync(int userId, string title, string message, string? link = null);
    }

    public class NotificationService : INotificationService
    {
        private readonly IHubContext<NotificationHub> _hubContext;
        private readonly GymDbContext _context;

        public NotificationService(IHubContext<NotificationHub> hubContext, GymDbContext context)
        {
            _hubContext = hubContext;
            _context = context;
        }

        // Send notification to a specific user
        public async Task SendNotificationToUser(
            int userId, 
            string type, 
            string title, 
            string message, 
            string? link = null, 
            int? relatedPostId = null, 
            int? relatedCommentId = null,
            string? actorName = null,
            string? actorAvatarUrl = null)
        {
            // Save to database
            var notification = new Notification
            {
                UserId = userId,
                Type = type,
                Title = title,
                Message = message,
                Link = link,
                IsRead = false,
                CreatedAt = DateTime.UtcNow,
                RelatedPostId = relatedPostId,
                RelatedCommentId = relatedCommentId,
                ActorName = actorName,
                ActorAvatarUrl = actorAvatarUrl
            };

            _context.Notifications.Add(notification);
            await _context.SaveChangesAsync();

            // Send via SignalR
            var notificationDto = new NotificationDto
            {
                Id = notification.Id,
                UserId = notification.UserId,
                Type = notification.Type,
                Title = notification.Title,
                Message = notification.Message,
                Link = notification.Link,
                IsRead = notification.IsRead,
                CreatedAt = notification.CreatedAt,
                RelatedPostId = notification.RelatedPostId,
                RelatedCommentId = notification.RelatedCommentId,
                ActorName = notification.ActorName,
                ActorAvatarUrl = notification.ActorAvatarUrl
            };

            await _hubContext.Clients.Group($"user_{userId}").SendAsync("ReceiveNotification", notificationDto);
            
            Console.WriteLine($"📨 [NotificationService] Sent notification to user {userId}: {title}");
        }

        // Send notification to all admins
        public async Task SendNotificationToAdmins(
            string type, 
            string title, 
            string message, 
            string? link = null, 
            int? relatedPostId = null,
            string? actorName = null,
            string? actorAvatarUrl = null)
        {
            // Get all admin IDs from Admins table
            var adminIds = await _context.Admins
                .Where(a => a.Status == "ACTIVE")
                .Select(a => a.AdminId)
                .ToListAsync();

            // Save notification for each admin
            // Note: Admins use AdminId as UserId in notifications
            foreach (var adminId in adminIds)
            {
                var notification = new Notification
                {
                    UserId = adminId,
                    Type = type,
                    Title = title,
                    Message = message,
                    Link = link,
                    IsRead = false,
                    CreatedAt = DateTime.UtcNow,
                    RelatedPostId = relatedPostId,
                    ActorName = actorName,
                    ActorAvatarUrl = actorAvatarUrl
                };

                _context.Notifications.Add(notification);
            }

            await _context.SaveChangesAsync();

            // Send via SignalR to admin group
            var notificationDto = new NotificationDto
            {
                Type = type,
                Title = title,
                Message = message,
                Link = link,
                IsRead = false,
                CreatedAt = DateTime.UtcNow,
                RelatedPostId = relatedPostId,
                ActorName = actorName,
                ActorAvatarUrl = actorAvatarUrl
            };

            await _hubContext.Clients.Group("admins").SendAsync("ReceiveNotification", notificationDto);
            
            Console.WriteLine($"📨 [NotificationService] Sent notification to all admins: {title}");
        }

        // Send notification to a specific staff member
        public async Task SendNotificationToStaff(
            int staffId,
            string type,
            string title,
            string message,
            string? link = null,
            string? actorName = null,
            string? actorAvatarUrl = null)
        {
            // Save to database (Staff use StaffId as UserId in notifications)
            var notification = new Notification
            {
                UserId = staffId,
                Type = type,
                Title = title,
                Message = message,
                Link = link,
                IsRead = false,
                CreatedAt = DateTime.UtcNow,
                ActorName = actorName,
                ActorAvatarUrl = actorAvatarUrl
            };

            _context.Notifications.Add(notification);
            await _context.SaveChangesAsync();

            // Send via SignalR to staff group
            var notificationDto = new NotificationDto
            {
                Id = notification.Id,
                UserId = notification.UserId,
                Type = notification.Type,
                Title = notification.Title,
                Message = notification.Message,
                Link = notification.Link,
                IsRead = notification.IsRead,
                CreatedAt = notification.CreatedAt,
                ActorName = notification.ActorName,
                ActorAvatarUrl = notification.ActorAvatarUrl
            };

            await _hubContext.Clients.Group($"staff_{staffId}").SendAsync("ReceiveNotification", notificationDto);
            
            Console.WriteLine($"📨 [NotificationService] Sent notification to staff {staffId}: {title}");
        }

        // Broadcast notification to all connected users
        public async Task BroadcastNotification(string type, string title, string message)
        {
            var notificationDto = new NotificationDto
            {
                Type = type,
                Title = title,
                Message = message,
                IsRead = false,
                CreatedAt = DateTime.UtcNow
            };

            await _hubContext.Clients.All.SendAsync("ReceiveNotification", notificationDto);
            
            Console.WriteLine($"📢 [NotificationService] Broadcast notification: {title}");
        }

        // Create notification when user creates a post (pending approval)
        public async Task CreatePostPendingNotificationAsync(int postId, int authorUserId)
        {
            var post = await _context.Posts.FirstOrDefaultAsync(p => p.Id == postId);
            if (post == null) return;

            var author = await _context.Users.FindAsync(authorUserId);
            var authorName = author?.FullName ?? post.Author;
            var authorAvatar = author?.AvatarUrl;

            await SendNotificationToAdmins(
                type: "post_pending",
                title: "Bài viết mới cần duyệt",
                message: $"{authorName} đã đăng bài viết mới: \"{post.Title}\"",
                link: $"/admin/posts/pending",
                relatedPostId: postId,
                actorName: authorName,
                actorAvatarUrl: authorAvatar
            );
        }

        // Create notification when admin approves a post
        public async Task CreatePostApprovedNotificationAsync(int postId, int authorUserId)
        {
            var post = await _context.Posts.FirstOrDefaultAsync(p => p.Id == postId);
            if (post == null) return;

            await SendNotificationToUser(
                userId: authorUserId,
                type: "post_approved",
                title: "Bài viết đã được duyệt",
                message: $"Bài viết \"{post.Title}\" của bạn đã được phê duyệt và xuất bản!",
                link: $"/news",
                relatedPostId: postId
            );
        }

        // Create notification when admin rejects a post
        public async Task CreatePostRejectedNotificationAsync(int postId, int authorUserId, string? reason = null)
        {
            var post = await _context.Posts.FirstOrDefaultAsync(p => p.Id == postId);
            if (post == null) return;

            var message = reason != null 
                ? $"Bài viết \"{post.Title}\" của bạn đã bị từ chối. Lý do: {reason}"
                : $"Bài viết \"{post.Title}\" của bạn đã bị từ chối.";

            await SendNotificationToUser(
                userId: authorUserId,
                type: "post_rejected",
                title: "Bài viết bị từ chối",
                message: message,
                link: $"/news",
                relatedPostId: postId
            );
        }

        // Create notification for new order
        public async Task CreateOrderNotificationAsync(int orderId, int userId)
        {
            var order = await _context.Orders
                .Include(o => o.User)
                .FirstOrDefaultAsync(o => o.OrderId == orderId);

            if (order == null) return;

            var userName = order.User?.FullName ?? "Khách hàng";
            var userAvatar = order.User?.AvatarUrl;

            await SendNotificationToAdmins(
                type: "order_new",
                title: "Đơn hàng mới",
                message: $"{userName} đã đặt đơn hàng mới #{orderId} - {order.TotalAmount:N0}đ",
                link: $"/admin/orders",
                actorName: userName,
                actorAvatarUrl: userAvatar
            );
        }

        // Create notification for new PT booking
        public async Task CreatePTBookingNotificationAsync(int bookingId, int userId)
        {
            var booking = await _context.PTBookings
                .Include(b => b.User)
                .Include(b => b.Trainer)
                .FirstOrDefaultAsync(b => b.Id == bookingId);

            if (booking == null) return;

            var userName = booking.User?.FullName ?? "Khách hàng";
            var userAvatar = booking.User?.AvatarUrl;
            var trainerName = booking.Trainer?.Name ?? "PT";

            await SendNotificationToAdmins(
                type: "pt_booking_new",
                title: "Đặt lịch PT mới",
                message: $"{userName} đã đặt lịch PT với {trainerName} - {booking.BookingDate:dd/MM/yyyy} {booking.StartTime}",
                link: $"/admin/pt-bookings",
                actorName: userName,
                actorAvatarUrl: userAvatar
            );
        }

        // Create notification for PT when they receive a new booking
        public async Task CreatePTBookingNotificationForTrainerAsync(int bookingId)
        {
            var booking = await _context.PTBookings
                .Include(b => b.User)
                .Include(b => b.Trainer)
                .FirstOrDefaultAsync(b => b.Id == bookingId);

            if (booking == null || booking.Trainer == null) return;

            // Check if trainer has StaffId
            if (!booking.Trainer.StaffId.HasValue)
            {
                Console.WriteLine($"⚠️ [NotificationService] Trainer {booking.Trainer.Id} has no StaffId, cannot send notification");
                return;
            }

            var userName = booking.User?.FullName ?? "Khách hàng";
            var userAvatar = booking.User?.AvatarUrl;

            await SendNotificationToStaff(
                staffId: booking.Trainer.StaffId.Value,
                type: "pt_booking_new",
                title: "Lịch tập mới",
                message: $"{userName} đã đặt lịch tập với bạn - {booking.BookingDate:dd/MM/yyyy} {booking.StartTime:hh\\:mm} - {booking.EndTime:hh\\:mm}",
                link: "/staff/schedule",
                actorName: userName,
                actorAvatarUrl: userAvatar
            );

            Console.WriteLine($"✅ [NotificationService] Sent booking notification to PT (StaffId={booking.Trainer.StaffId.Value})");
        }

        // Create notification for PT when they receive a new rating
        public async Task CreatePTRatingNotificationForTrainerAsync(int ratingId)
        {
            var rating = await _context.PTRatings
                .Include(r => r.Booking)
                    .ThenInclude(b => b!.User)
                .Include(r => r.Booking)
                    .ThenInclude(b => b!.Trainer)
                .FirstOrDefaultAsync(r => r.Id == ratingId);

            if (rating == null || rating.Booking == null || rating.Booking.Trainer == null) return;

            // Check if trainer has StaffId
            if (!rating.Booking.Trainer.StaffId.HasValue)
            {
                Console.WriteLine($"⚠️ [NotificationService] Trainer {rating.Booking.Trainer.Id} has no StaffId, cannot send notification");
                return;
            }

            var userName = rating.Booking.User?.FullName ?? "Khách hàng";
            var userAvatar = rating.Booking.User?.AvatarUrl;
            var stars = new string('⭐', rating.Rating);

            await SendNotificationToStaff(
                staffId: rating.Booking.Trainer.StaffId.Value,
                type: "pt_rating_new",
                title: "Đánh giá mới",
                message: $"{userName} đã đánh giá bạn {stars} ({rating.Rating}/5) - \"{rating.Review}\"",
                link: "/staff/ratings",
                actorName: userName,
                actorAvatarUrl: userAvatar
            );

            Console.WriteLine($"✅ [NotificationService] Sent rating notification to PT (StaffId={rating.Booking.Trainer.StaffId.Value})");
        }

        // Create notification when someone likes a post
        public async Task CreateLikeNotificationAsync(int postId, int actorUserId)
        {
            var post = await _context.Posts.FirstOrDefaultAsync(p => p.Id == postId);
            if (post == null) return;

            var actor = await _context.Users.FindAsync(actorUserId);
            if (actor == null) return;

            // Get post author
            var postAuthor = await _context.Users.FirstOrDefaultAsync(u => u.FullName == post.Author);
            if (postAuthor == null) return;

            // Don't notify if user likes their own post
            if (postAuthor.UserId == actorUserId) return;

            await SendNotificationToUser(
                userId: postAuthor.UserId,
                type: "like",
                title: "Có người thích bài viết của bạn",
                message: $"{actor.FullName} đã thích bài viết \"{post.Title}\"",
                link: $"/news",
                relatedPostId: postId,
                actorName: actor.FullName,
                actorAvatarUrl: actor.AvatarUrl
            );
        }

        // Create notification when someone comments on a post
        public async Task CreateCommentNotificationAsync(int postId, int commentId, int actorUserId)
        {
            var post = await _context.Posts.FirstOrDefaultAsync(p => p.Id == postId);
            if (post == null) return;

            var actor = await _context.Users.FindAsync(actorUserId);
            if (actor == null) return;

            // Get post author
            var postAuthor = await _context.Users.FirstOrDefaultAsync(u => u.FullName == post.Author);
            if (postAuthor == null) return;

            // Don't notify if user comments on their own post
            if (postAuthor.UserId == actorUserId) return;

            await SendNotificationToUser(
                userId: postAuthor.UserId,
                type: "comment",
                title: "Có bình luận mới",
                message: $"{actor.FullName} đã bình luận về bài viết \"{post.Title}\"",
                link: $"/news",
                relatedPostId: postId,
                relatedCommentId: commentId,
                actorName: actor.FullName,
                actorAvatarUrl: actor.AvatarUrl
            );
        }

        // Create notification when someone replies to a comment
        public async Task CreateReplyNotificationAsync(int commentId, int replyId, int actorUserId)
        {
            var comment = await _context.PostComments
                .Include(c => c.Post)
                .FirstOrDefaultAsync(c => c.Id == commentId);

            if (comment == null) return;

            var actor = await _context.Users.FindAsync(actorUserId);
            if (actor == null) return;

            // Don't notify if user replies to their own comment
            if (comment.UserId == actorUserId) return;

            await SendNotificationToUser(
                userId: comment.UserId,
                type: "reply",
                title: "Có người trả lời bình luận của bạn",
                message: $"{actor.FullName} đã trả lời bình luận của bạn",
                link: $"/news",
                relatedPostId: comment.PostId,
                relatedCommentId: replyId,
                actorName: actor.FullName,
                actorAvatarUrl: actor.AvatarUrl
            );
        }

        // Create notification for discount
        public async Task CreateDiscountNotificationAsync(int userId, string discountCode, int discountPercent)
        {
            await SendNotificationToUser(
                userId: userId,
                type: "discount",
                title: "Mã giảm giá mới!",
                message: $"Bạn nhận được mã giảm giá {discountPercent}%: {discountCode}",
                link: "/store"
            );
        }

        // Create system notification
        public async Task CreateSystemNotificationAsync(int userId, string title, string message, string? link = null)
        {
            await SendNotificationToUser(
                userId: userId,
                type: "system",
                title: title,
                message: message,
                link: link
            );
        }
    }
}
