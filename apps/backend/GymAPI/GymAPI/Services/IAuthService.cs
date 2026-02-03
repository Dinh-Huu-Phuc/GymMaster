using GymAPI.DTOs;

namespace GymAPI.Services
{
    public interface IAuthService
    {
        Task<LoginResponseDto> LoginAsync(LoginRequestDto request);
        Task<RegisterResponseDto> RegisterAsync(RegisterRequestDto request);
        Task<RegisterResponseDto> RegisterWithMembershipAsync(RegisterWithMembershipDto request);
        Task<ApiResponseDto> ForgotPasswordAsync(ForgotPasswordRequestDto request);
        Task<ApiResponseDto> ResetPasswordAsync(ResetPasswordRequestDto request);
        Task<ApiResponseDto> CreateDefaultAdminAsync();
        string GenerateJwtToken(UserDto user, bool rememberMe = false);
        Task<UserDto?> GetUserProfileAsync(int userId);
        Task<UserDto?> GetUserByMembershipIdAsync(string membershipId);
        Task<ApiResponseDto> UpdateProfileAsync(int userId, UpdateProfileDto request);
        Task<ApiResponseDto> UploadAvatarAsync(int userId, IFormFile file);
        Task<List<UserDto>> GetAllUsersAsync();
        Task<ApiResponseDto> UpdateUserAsync(int userId, UpdateUserDto request);
    }
}