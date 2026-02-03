using System.ComponentModel.DataAnnotations;

namespace GymAPI.Models
{
    public class Post
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(200)]
        public string Title { get; set; } = string.Empty;

        [Required]
        [MaxLength(500)]
        public string Summary { get; set; } = string.Empty;

        [Required]
        public string Content { get; set; } = string.Empty;

        [MaxLength(500)]
        public string? ImageUrl { get; set; }

        [Required]
        [MaxLength(100)]
        public string Category { get; set; } = string.Empty; // "Tin tức", "Sự kiện", "Hướng dẫn", "Thành tích"

        [Required]
        [MaxLength(100)]
        public string Author { get; set; } = string.Empty;

        public int ViewCount { get; set; } = 0;

        public bool IsPublished { get; set; } = true;

        public bool IsFeatured { get; set; } = false;

        [MaxLength(500)]
        public string? Tags { get; set; } // Comma-separated tags

        [Required]
        [MaxLength(20)]
        public string Status { get; set; } = "Pending"; // Pending, Approved, Rejected

        public int? ApprovedBy { get; set; } // Admin/Staff UserId who approved

        public DateTime? ApprovedAt { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? UpdatedAt { get; set; }

        public DateTime? PublishedAt { get; set; }

        // Navigation properties
        public ICollection<PostLike> Likes { get; set; } = new List<PostLike>();
        public ICollection<PostComment> Comments { get; set; } = new List<PostComment>();
    }
}
