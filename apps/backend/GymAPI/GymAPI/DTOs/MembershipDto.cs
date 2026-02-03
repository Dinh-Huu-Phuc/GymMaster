namespace GymAPI.DTOs
{
    public class MembershipPlanDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public decimal? OriginalPrice { get; set; }
        public int? DiscountPercent { get; set; }
        public int DurationDays { get; set; }
        public string? Features { get; set; }
        public bool IsActive { get; set; }
    }

    public class PurchaseMembershipDto
    {
        public int MembershipPlanId { get; set; }
        public string PaymentMethod { get; set; } = "CASH"; // "CASH", "CARD", "TRANSFER"
        public string? Notes { get; set; }
    }

    public class MembershipPurchaseDto
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public string UserName { get; set; } = string.Empty;
        public int MembershipPlanId { get; set; }
        public string MembershipPlanName { get; set; } = string.Empty;
        public decimal PaidAmount { get; set; }
        public string PaymentMethod { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public string? TransactionId { get; set; }
        public DateTime PurchaseDate { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public string? Notes { get; set; }
    }

    public class CreateMembershipPlanDto
    {
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public int DurationDays { get; set; }
        public string? Features { get; set; }
    }

    public class UpdateMembershipPlanDto
    {
        public string? Name { get; set; }
        public string? Description { get; set; }
        public decimal? Price { get; set; }
        public decimal? OriginalPrice { get; set; }
        public int? DiscountPercent { get; set; }
        public int? DurationDays { get; set; }
        public string? Features { get; set; }
        public bool? IsActive { get; set; }
    }

    public class UpdatePurchaseStatusDto
    {
        public string Status { get; set; } = string.Empty;
    }
}
