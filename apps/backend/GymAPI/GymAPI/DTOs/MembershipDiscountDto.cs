namespace GymAPI.DTOs
{
    public class MembershipDiscountDto
    {
        public int Id { get; set; }
        public int MembershipPlanId { get; set; }
        public string MembershipPlanName { get; set; } = string.Empty;
        public int? UserId { get; set; }
        public string? UserName { get; set; }
        public string? UserEmail { get; set; }
        public int DiscountPercent { get; set; }
        public string DiscountType { get; set; } = string.Empty;
        public string? Description { get; set; }
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class CreateMembershipDiscountDto
    {
        public int MembershipPlanId { get; set; }
        public int? UserId { get; set; } // Null = All users
        public int DiscountPercent { get; set; }
        public string DiscountType { get; set; } = "SPECIFIC"; // "SPECIFIC", "ALL_USERS", "HOLIDAY"
        public string? Description { get; set; }
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
    }

    public class UpdateMembershipDiscountDto
    {
        public int? DiscountPercent { get; set; }
        public string? Description { get; set; }
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public bool? IsActive { get; set; }
    }

    public class ApplyDiscountToUsersDto
    {
        public int MembershipPlanId { get; set; }
        public List<int> UserIds { get; set; } = new();
        public int DiscountPercent { get; set; }
        public string? Description { get; set; }
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
    }

    public class ApplyHolidayDiscountDto
    {
        public int MembershipPlanId { get; set; }
        public int DiscountPercent { get; set; }
        public string Description { get; set; } = "Giảm giá dịp lễ";
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
    }
}
