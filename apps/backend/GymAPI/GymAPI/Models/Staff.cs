using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace GymAPI.Models
{
    public class Staff
    {
        [Key]
        public int StaffId { get; set; }

        [Required]
        [StringLength(100)]
        public string FullName { get; set; } = string.Empty;

        [Required]
        [StringLength(50)]
        public string Username { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required]
        [StringLength(255)]
        public string PasswordHash { get; set; } = string.Empty;

        [StringLength(20)]
        public string? PhoneNumber { get; set; }

        [Required]
        [StringLength(20)]
        public string Role { get; set; } = "PT"; // "PT" (Personal Trainer), "Staff", "Manager"

        [Required]
        [StringLength(20)]
        public string Status { get; set; } = "ACTIVE"; // "ACTIVE", "INACTIVE"

        // Phân quyền theo lĩnh vực (JSON array)
        // VD: ["Tay", "Chân", "Cardio", "Yoga", "Bodybuilding"]
        [StringLength(500)]
        public string? Permissions { get; set; }

        // Link to Trainer profile (if PT)
        public int? TrainerId { get; set; }

        [ForeignKey("TrainerId")]
        public Trainer? Trainer { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        [StringLength(500)]
        public string? AvatarUrl { get; set; }

        [StringLength(1000)]
        public string? Notes { get; set; } // Ghi chú về nhân viên

        // Giá theo giờ cho PT (VNĐ)
        [Column(TypeName = "decimal(18,2)")]
        public decimal? HourlyRate { get; set; }

        // Face recognition descriptor (128-dimensional vector stored as JSON)
        public string? FaceDescriptor { get; set; }
    }
}
