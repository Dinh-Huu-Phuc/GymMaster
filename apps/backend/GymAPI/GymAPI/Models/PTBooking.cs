using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace GymAPI.Models
{
    public class PTBooking
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int UserId { get; set; }

        [ForeignKey("UserId")]
        public User? User { get; set; }

        [Required]
        public int TrainerId { get; set; }

        [ForeignKey("TrainerId")]
        public Trainer? Trainer { get; set; }

        [Required]
        public DateTime BookingDate { get; set; }

        [Required]
        public TimeSpan StartTime { get; set; }

        [Required]
        public TimeSpan EndTime { get; set; }

        [Required]
        [MaxLength(50)]
        public string Status { get; set; } = "Pending"; // Pending, Confirmed, Cancelled, Completed

        [MaxLength(500)]
        public string? Notes { get; set; }

        [MaxLength(20)]
        public string? PhoneNumber { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal? HourlyRate { get; set; } // Session price at time of booking (immutable)

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? UpdatedAt { get; set; }

        // Navigation property for rating
        public virtual PTRating? Rating { get; set; }
    }

    public class Trainer
    {
        [Key]
        public int Id { get; set; }

        // ✅ StaffId for mapping to Staff table (for PT availability)
        public int? StaffId { get; set; }

        [Required]
        [MaxLength(100)]
        public string Name { get; set; } = string.Empty;

        [MaxLength(100)]
        public string Specialization { get; set; } = string.Empty;

        [MaxLength(1000)]
        public string Bio { get; set; } = string.Empty;

        [MaxLength(255)]
        public string? ImageUrl { get; set; }

        public int YearsOfExperience { get; set; }

        public decimal Rating { get; set; } = 5.0m;

        public bool IsAvailable { get; set; } = true;

        // ✅ Thông tin chi tiết mới
        [MaxLength(500)]
        public string? Certifications { get; set; } // Chứng chỉ (VD: "ISSA, NASM, ACE")

        [MaxLength(500)]
        public string? Achievements { get; set; } // Thành tích (VD: "Vô địch Bodybuilding 2020")

        [MaxLength(200)]
        public string? Languages { get; set; } // Ngôn ngữ (VD: "Tiếng Việt, English")

        [MaxLength(500)]
        public string? TrainingStyle { get; set; } // Phong cách tập (VD: "High Intensity, Functional Training")

        [MaxLength(500)]
        public string? Expertise { get; set; } // Chuyên môn (VD: "Giảm cân, Tăng cơ, Phục hồi chấn thương")

        [MaxLength(10)]
        public string? Gender { get; set; } // Giới tính (Nam/Nữ)

        [MaxLength(200)]
        public string? ExpertiseArea { get; set; } // Chuyên gia về (VD: "Yoga, Pilates", "Bodybuilding", "CrossFit")

        [MaxLength(20)]
        public string? PhoneNumber { get; set; } // Số điện thoại liên hệ

        [MaxLength(100)]
        public string? Email { get; set; } // Email

        [MaxLength(200)]
        public string? SocialMedia { get; set; } // Social media (VD: "@trainer_instagram")

        public int TotalClients { get; set; } = 0; // Tổng số học viên đã huấn luyện

        public int SuccessStories { get; set; } = 0; // Số câu chuyện thành công

        [Column(TypeName = "decimal(18,2)")]
        public decimal? HourlyRate { get; set; } // Giá theo giờ (VNĐ)

        // Rating columns
        [Column(TypeName = "decimal(3,2)")]
        public decimal AverageRating { get; set; } = 0.0m;

        public int TotalRatings { get; set; } = 0;

        // ✅ Foreign key to Staff table
        [ForeignKey("StaffId")]
        public virtual Staff? Staff { get; set; }

        public ICollection<PTBooking> Bookings { get; set; } = new List<PTBooking>();
        
        // Navigation property for ratings
        public ICollection<PTRating> Ratings { get; set; } = new List<PTRating>();
    }
}
