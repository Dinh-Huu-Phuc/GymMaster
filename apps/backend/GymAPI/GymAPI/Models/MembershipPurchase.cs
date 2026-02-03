using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace GymAPI.Models
{
    public class MembershipPurchase
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int UserId { get; set; }

        [Required]
        public int MembershipPlanId { get; set; }

        [Required]
        [Column(TypeName = "decimal(10,2)")]
        public decimal PaidAmount { get; set; }

        [Required]
        [StringLength(20)]
        public string PaymentMethod { get; set; } = string.Empty; // "CASH", "CARD", "TRANSFER"

        [Required]
        [StringLength(20)]
        public string Status { get; set; } = "PENDING"; // "PENDING", "COMPLETED", "FAILED"

        [StringLength(100)]
        public string? TransactionId { get; set; }

        public DateTime PurchaseDate { get; set; } = DateTime.UtcNow;

        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }

        [StringLength(500)]
        public string? Notes { get; set; }

        // Navigation properties
        public virtual User? User { get; set; }
        public virtual MembershipPlan? MembershipPlan { get; set; }
    }
}
