namespace GymAPI.DTOs
{
    public class UserDto
    {
        public int UserId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public string MembershipType { get; set; } = string.Empty;
        public decimal MembershipPrice { get; set; }
        public string? MembershipId { get; set; }
        public string Status { get; set; } = string.Empty;
        public DateTime? MembershipStartDate { get; set; }
        public DateTime? MembershipEndDate { get; set; }
        public string Role { get; set; } = "Member";
        public string? AvatarUrl { get; set; }
        public DateTime DateOfBirth { get; set; }
        public string Gender { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }
}