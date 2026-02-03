using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace GymAPI.Models
{
    public class MembershipDiscount
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int MembershipPlanId { get; set; }

        [ForeignKey("MembershipPlanId")]
        public MembershipPlan? MembershipPlan { get; set; }

        // Null = Áp dụng cho tất cả users
        public int? UserId { get; set; }

        [ForeignKey("UserId")]
        public User? User { get; set; }

        [Required]
        [Range(0, 100)]
        public int DiscountPercent { get; set; }

        [Required]
        [StringLength(50)]
        public string DiscountType { get; set; } = "SPECIFIC"; // "SPECIFIC", "ALL_USERS", "HOLIDAY"

        [StringLength(200)]
        public string? Description { get; set; } // VD: "Giảm giá Tết 2026"

        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }

        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }
}
