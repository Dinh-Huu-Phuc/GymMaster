namespace GymAPI.DTOs
{
    public class RegisterWithMembershipDto
    {
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string ConfirmPassword { get; set; } = string.Empty;
        public string DateOfBirth { get; set; } = string.Empty;
        public string Gender { get; set; } = string.Empty;
        public int MembershipPlanId { get; set; }
        public string PaymentMethod { get; set; } = string.Empty;
    }
}
