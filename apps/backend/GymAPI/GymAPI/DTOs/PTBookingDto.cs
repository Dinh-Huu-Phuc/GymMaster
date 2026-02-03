namespace GymAPI.DTOs
{
    public class TrainerDto
    {
        public int Id { get; set; }
        public int? StaffId { get; set; } // ✅ StaffId for PT availability mapping
        public string Name { get; set; } = string.Empty;
        public string Specialization { get; set; } = string.Empty;
        public string Bio { get; set; } = string.Empty;
        public string? ImageUrl { get; set; }
        public int YearsOfExperience { get; set; }
        public decimal Rating { get; set; }
        public bool IsAvailable { get; set; }
        
        // ✅ Thông tin chi tiết mới
        public string? Certifications { get; set; }
        public string? Achievements { get; set; }
        public string? Languages { get; set; }
        public string? TrainingStyle { get; set; }
        public string? Expertise { get; set; }
        public string? Gender { get; set; } // ✅ Giới tính
        public string? ExpertiseArea { get; set; } // ✅ Chuyên gia về
        public string? PhoneNumber { get; set; }
        public string? Email { get; set; }
        public string? SocialMedia { get; set; }
        public int TotalClients { get; set; }
        public int SuccessStories { get; set; }
        public decimal? HourlyRate { get; set; } // ✅ Giá theo giờ (VNĐ)
    }

    public class PTBookingDto
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public string UserName { get; set; } = string.Empty;
        public int TrainerId { get; set; }
        public string TrainerName { get; set; } = string.Empty;
        public DateTime BookingDate { get; set; }
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
        public string Status { get; set; } = string.Empty;
        public string? Notes { get; set; }
        public string? PhoneNumber { get; set; }
        public decimal? HourlyRate { get; set; } // Session price at time of booking
        public DateTime CreatedAt { get; set; }
        public bool HasRated { get; set; }
        public PTRatingDto? Rating { get; set; }
    }

    public class CreatePTBookingDto
    {
        public int TrainerId { get; set; }
        public DateTime BookingDate { get; set; }
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
        public string? Notes { get; set; }
        public string? PhoneNumber { get; set; }
    }

    public class UpdatePTBookingDto
    {
        public DateTime? BookingDate { get; set; }
        public TimeSpan? StartTime { get; set; }
        public TimeSpan? EndTime { get; set; }
        public string? Status { get; set; }
        public string? Notes { get; set; }
    }

    public class AvailableSlotDto
    {
        public DateTime Date { get; set; }
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
        public bool IsAvailable { get; set; }
    }

    public class UpdateBookingStatusDto
    {
        public string Status { get; set; } = string.Empty;
    }

    public class UpdateTrainerDto
    {
        public string? Name { get; set; }
        public string? Specialization { get; set; }
        public string? Bio { get; set; }
        public string? ImageUrl { get; set; }
        public int? YearsOfExperience { get; set; }
        public decimal? Rating { get; set; }
        public bool? IsAvailable { get; set; }
        
        // ✅ Thông tin chi tiết mới
        public string? Certifications { get; set; }
        public string? Achievements { get; set; }
        public string? Languages { get; set; }
        public string? TrainingStyle { get; set; }
        public string? Expertise { get; set; }
        public string? Gender { get; set; } // ✅ Giới tính
        public string? ExpertiseArea { get; set; } // ✅ Chuyên gia về
        public string? PhoneNumber { get; set; }
        public string? Email { get; set; }
        public string? SocialMedia { get; set; }
        public int? TotalClients { get; set; }
        public int? SuccessStories { get; set; }
        public decimal? HourlyRate { get; set; } // ✅ Giá theo giờ (VNĐ)
        public int? StaffId { get; set; } // ✅ Link to Staff account (auto-link 2 chiều)
    }

    public class CreateTrainerDto
    {
        public string Name { get; set; } = string.Empty;
        public string Specialization { get; set; } = string.Empty;
        public string? Bio { get; set; }
        public string? ImageUrl { get; set; }
        public int YearsOfExperience { get; set; }
        public decimal Rating { get; set; }
        public bool IsAvailable { get; set; } = true;
        
        // ✅ Thông tin chi tiết mới
        public string? Certifications { get; set; }
        public string? Achievements { get; set; }
        public string? Languages { get; set; }
        public string? TrainingStyle { get; set; }
        public string? Expertise { get; set; }
        public string? Gender { get; set; } // ✅ Giới tính
        public string? ExpertiseArea { get; set; } // ✅ Chuyên gia về
        public string? PhoneNumber { get; set; }
        public string? Email { get; set; }
        public string? SocialMedia { get; set; }
        public int TotalClients { get; set; } = 0;
        public int SuccessStories { get; set; } = 0;
        public decimal? HourlyRate { get; set; } // ✅ Giá theo giờ (VNĐ)
        public int? StaffId { get; set; } // ✅ Link to Staff account (auto-link 2 chiều)
    }
}
