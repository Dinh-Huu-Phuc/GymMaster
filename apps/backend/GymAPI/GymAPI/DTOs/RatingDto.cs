using System.ComponentModel.DataAnnotations;

namespace GymAPI.DTOs
{
    public class RatingRequest
    {
        [Required(ErrorMessage = "Rating is required")]
        [Range(1, 5, ErrorMessage = "Rating must be between 1 and 5")]
        public int Rating { get; set; }

        [MaxLength(1000, ErrorMessage = "Review cannot exceed 1000 characters")]
        public string? Review { get; set; }
    }

    public class RatingResponse
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public decimal? NewAverageRating { get; set; }
    }

    public class PTRatingDto
    {
        public int Id { get; set; }
        public int BookingId { get; set; }
        public int Rating { get; set; }
        public string? Review { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class StaffRatingDto
    {
        public int Id { get; set; }
        public int BookingId { get; set; }
        public string MemberName { get; set; } = string.Empty;
        public DateTime BookingDate { get; set; }
        public string StartTime { get; set; } = string.Empty;
        public string EndTime { get; set; } = string.Empty;
        public int Rating { get; set; }
        public string? Review { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class AdminRatingDto
    {
        public int Id { get; set; }
        public int BookingId { get; set; }
        public string MemberName { get; set; } = string.Empty;
        public string TrainerName { get; set; } = string.Empty;
        public int TrainerId { get; set; }
        public DateTime BookingDate { get; set; }
        public string StartTime { get; set; } = string.Empty;
        public string EndTime { get; set; } = string.Empty;
        public int Rating { get; set; }
        public string? Review { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
