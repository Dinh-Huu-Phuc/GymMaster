using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace GymAPI.Models
{
    public class Commission
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int BookingId { get; set; }

        [Required]
        public int TrainerId { get; set; }

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal SessionPrice { get; set; }

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal GymRevenue { get; set; }

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal PTCommission { get; set; }

        [Required]
        public DateTime CompletedAt { get; set; }

        [Required]
        public int CompletedBy { get; set; }

        [Required]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Navigation properties
        public PTBooking? Booking { get; set; }
        public User? CompletedByUser { get; set; }
    }
}
