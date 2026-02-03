using System.ComponentModel.DataAnnotations;

namespace GymAPI.DTOs
{
    // DTO for displaying staff information
    public class StaffDto
    {
        public int StaffId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Username { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? PhoneNumber { get; set; }
        public string Role { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public List<string> Permissions { get; set; } = new List<string>();
        public int? TrainerId { get; set; }
        public string? TrainerName { get; set; }
        public decimal? HourlyRate { get; set; } // ✅ Thêm hourlyRate từ Trainer
        public string? AvatarUrl { get; set; }
        public string? Notes { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }

    // DTO for creating new staff
    public class CreateStaffDto
    {
        [Required(ErrorMessage = "Họ tên là bắt buộc")]
        [StringLength(100)]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Username là bắt buộc")]
        [StringLength(50)]
        public string Username { get; set; } = string.Empty;

        [Required(ErrorMessage = "Email là bắt buộc")]
        [EmailAddress(ErrorMessage = "Email không hợp lệ")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Mật khẩu là bắt buộc")]
        [StringLength(100, MinimumLength = 6, ErrorMessage = "Mật khẩu phải có ít nhất 6 ký tự")]
        public string Password { get; set; } = string.Empty;

        [StringLength(20)]
        public string? PhoneNumber { get; set; }

        [Required]
        [StringLength(20)]
        public string Role { get; set; } = "PT";

        // Phân quyền theo lĩnh vực
        public List<string> Permissions { get; set; } = new List<string>();

        // Link to existing trainer (optional)
        public int? TrainerId { get; set; }

        public string? AvatarUrl { get; set; }
        public string? Notes { get; set; }
    }

    // DTO for updating staff
    public class UpdateStaffDto
    {
        [StringLength(100)]
        public string? FullName { get; set; }

        [EmailAddress]
        public string? Email { get; set; }

        [StringLength(20)]
        public string? PhoneNumber { get; set; }

        [StringLength(20)]
        public string? Role { get; set; }

        [StringLength(20)]
        public string? Status { get; set; }

        public List<string>? Permissions { get; set; }

        public int? TrainerId { get; set; }

        public string? AvatarUrl { get; set; }
        public string? Notes { get; set; }
    }

    // DTO for staff login
    public class StaffLoginDto
    {
        [Required(ErrorMessage = "Username là bắt buộc")]
        public string Username { get; set; } = string.Empty;

        [Required(ErrorMessage = "Mật khẩu là bắt buộc")]
        public string Password { get; set; } = string.Empty;
    }

    // DTO for staff login response
    public class StaffLoginResponseDto
    {
        public string Token { get; set; } = string.Empty;
        public StaffDto Staff { get; set; } = new StaffDto();
    }

    // DTO for changing password
    public class ChangePasswordDto
    {
        [Required]
        public string CurrentPassword { get; set; } = string.Empty;

        [Required]
        [StringLength(100, MinimumLength = 6)]
        public string NewPassword { get; set; } = string.Empty;
    }

    // DTO for linking staff to trainer
    public class LinkStaffTrainerDto
    {
        [Required]
        public int StaffId { get; set; }

        [Required]
        public int TrainerId { get; set; }
    }

    // Result for link operation
    public class LinkResult
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
    }
}

    // DTO for PT Statistics
    public class PTStatsDto
    {
        public int TotalBookings { get; set; }
        public int CompletedBookings { get; set; }
        public int CancelledBookings { get; set; }
        public int PendingBookings { get; set; }
        public decimal TotalRevenue { get; set; }
        public decimal TotalCommission { get; set; }
        public double AverageRating { get; set; }
        public int TotalRatings { get; set; }
    }
