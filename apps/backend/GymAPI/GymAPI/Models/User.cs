using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace GymAPI.Models
{
    public class User
    {
        [Key]
        public int UserId { get; set; }

        [Required]
        [StringLength(100)]
        public string FullName { get; set; } = string.Empty;

        [Required]
        [StringLength(15)]
        public string Phone { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required]
        [StringLength(255)]
        public string PasswordHash { get; set; } = string.Empty;

        [Required]
        public DateTime DateOfBirth { get; set; }

        [Required]
        [StringLength(10)]
        public string Gender { get; set; } = string.Empty; // "Male", "Female", "Other"

        [Required]
        [StringLength(20)]
        public string MembershipType { get; set; } = string.Empty; // "STARTER", "ELITE PRO", "ROYAL VIP"

        [Column(TypeName = "decimal(10,2)")]
        public decimal MembershipPrice { get; set; }

        [StringLength(20)]
        public string? MembershipId { get; set; } // Mã thẻ hội viên

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        [StringLength(20)]
        public string Status { get; set; } = "ACTIVE"; // "ACTIVE", "INACTIVE", "SUSPENDED"

        public DateTime? MembershipStartDate { get; set; }
        public DateTime? MembershipEndDate { get; set; }

        // QR Code for member check-in (Base64 encoded PNG)
        public string? QrCodeBase64 { get; set; }

        // Profile avatar URL
        [StringLength(500)]
        public string? AvatarUrl { get; set; }

        // Face recognition descriptor (128-dimensional vector stored as JSON)
        public string? FaceDescriptor { get; set; }

        // Navigation properties
        public virtual ICollection<PasswordResetToken> PasswordResetTokens { get; set; } = new List<PasswordResetToken>();
    }
}