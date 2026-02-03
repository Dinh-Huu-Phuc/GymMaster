namespace GymAPI.DTOs
{
    public class NotificationDto
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public string Type { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public string? Link { get; set; }
        public bool IsRead { get; set; }
        public DateTime CreatedAt { get; set; }
        public int? RelatedPostId { get; set; }
        public int? RelatedCommentId { get; set; }
        public int? RelatedDiscountId { get; set; }
        public string? ActorName { get; set; }
        public string? ActorAvatarUrl { get; set; }
    }
    
    public class NotificationSummaryDto
    {
        public int TotalCount { get; set; }
        public int UnreadCount { get; set; }
        public List<NotificationDto> Notifications { get; set; } = new();
    }
    
    public class MarkAsReadDto
    {
        public List<int> NotificationIds { get; set; } = new();
    }
}
