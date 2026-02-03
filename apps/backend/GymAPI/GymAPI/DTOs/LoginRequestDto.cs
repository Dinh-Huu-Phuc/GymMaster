using System.ComponentModel.DataAnnotations;

namespace GymAPI.DTOs
{
    public class LoginRequestDto
    {
        [Required(ErrorMessage = "Email hoặc mã thẻ hội viên là bắt buộc")]
        public string EmailOrMembershipId { get; set; } = string.Empty;

        [Required(ErrorMessage = "Mật khẩu là bắt buộc")]
        [MinLength(6, ErrorMessage = "Mật khẩu phải có ít nhất 6 ký tự")]
        public string Password { get; set; } = string.Empty;

        public bool RememberMe { get; set; } = false;
    }
}