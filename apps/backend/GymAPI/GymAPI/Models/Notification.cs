namespace GymAPI.Models
{
    public class Notification
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public string Type { get; set; } = string.Empty; // "like", "comment", "discount", "system"
        public string Title { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public string? Link { get; set; } // Link to related content
        public bool IsRead { get; set; } = false;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        
        // Related data
        public int? RelatedPostId { get; set; }
        public int? RelatedCommentId { get; set; }
        public int? RelatedDiscountId { get; set; }
        public string? ActorName { get; set; } // Who triggered the notification
        public string? ActorAvatarUrl { get; set; }
        
        // Navigation property
        public virtual User? User { get; set; }
    }
}
