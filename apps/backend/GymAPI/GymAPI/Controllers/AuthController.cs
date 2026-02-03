using GymAPI.DTOs;
using GymAPI.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GymAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;

        public AuthController(IAuthService authService)
        {
            _authService = authService;
        }

        [HttpPost("login")]
        public async Task<ActionResult<LoginResponseDto>> Login([FromBody] LoginRequestDto request)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(
                    new LoginResponseDto { Success = false, Message = "Dữ liệu không hợp lệ" }
                );
            }

            var result = await _authService.LoginAsync(request);

            if (result.Success)
            {
                return Ok(result);
            }

            return BadRequest(result);
        }

        [HttpPost("register")]
        public async Task<ActionResult<RegisterResponseDto>> Register(
            [FromBody] RegisterRequestDto request
        )
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(
                    new RegisterResponseDto { Success = false, Message = "Dữ liệu không hợp lệ" }
                );
            }

            var result = await _authService.RegisterAsync(request);

            if (result.Success)
            {
                return Ok(result);
            }

            return BadRequest(result);
        }

        [HttpPost("register-with-membership")]
        public async Task<ActionResult<RegisterResponseDto>> RegisterWithMembership(
            [FromBody] RegisterWithMembershipDto request
        )
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(
                    new RegisterResponseDto { Success = false, Message = "Dữ liệu không hợp lệ" }
                );
            }

            var result = await _authService.RegisterWithMembershipAsync(request);

            if (result.Success)
            {
                return Ok(result);
            }

            return BadRequest(result);
        }

        [HttpPost("forgot-password")]
        public async Task<ActionResult<ApiResponseDto>> ForgotPassword(
            [FromBody] ForgotPasswordRequestDto request
        )
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(
                    new ApiResponseDto { Success = false, Message = "Email không hợp lệ" }
                );
            }

            var result = await _authService.ForgotPasswordAsync(request);
            return Ok(result);
        }

        [HttpPost("reset-password")]
        public async Task<ActionResult<ApiResponseDto>> ResetPassword(
            [FromBody] ResetPasswordRequestDto request
        )
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(
                    new ApiResponseDto { Success = false, Message = "Dữ liệu không hợp lệ" }
                );
            }

            var result = await _authService.ResetPasswordAsync(request);

            if (result.Success)
            {
                return Ok(result);
            }

            return BadRequest(result);
        }

        [HttpPost("create-default-admin")]
        public async Task<ActionResult<ApiResponseDto>> CreateDefaultAdmin()
        {
            try
            {
                var result = await _authService.CreateDefaultAdminAsync();
                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest(new ApiResponseDto { Success = false, Message = ex.Message });
            }
        }

        [HttpGet("profile/{userId}")]
        public async Task<ActionResult<UserDto>> GetProfile(int userId)
        {
            var user = await _authService.GetUserProfileAsync(userId);
            if (user == null)
            {
                return NotFound(
                    new ApiResponseDto { Success = false, Message = "Không tìm thấy người dùng" }
                );
            }
            return Ok(user);
        }

        [HttpGet("profile/membership/{membershipId}")]
        public async Task<ActionResult<UserDto>> GetProfileByMembershipId(string membershipId)
        {
            var user = await _authService.GetUserByMembershipIdAsync(membershipId);
            if (user == null)
            {
                return NotFound(
                    new ApiResponseDto { Success = false, Message = "Không tìm thấy người dùng" }
                );
            }
            return Ok(user);
        }

        [HttpGet("users")]
        public async Task<ActionResult<List<UserDto>>> GetAllUsers()
        {
            var users = await _authService.GetAllUsersAsync();
            return Ok(users);
        }

        [HttpPut("users/{userId}")]
        public async Task<ActionResult<ApiResponseDto>> UpdateUser(
            int userId,
            [FromBody] UpdateUserDto request
        )
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(
                    new ApiResponseDto { Success = false, Message = "Dữ liệu không hợp lệ" }
                );
            }

            var result = await _authService.UpdateUserAsync(userId, request);

            if (result.Success)
            {
                return Ok(result);
            }

            return BadRequest(result);
        }

        [HttpPut("profile/{userId}")]
        public async Task<ActionResult<ApiResponseDto>> UpdateProfile(
            int userId,
            [FromBody] UpdateProfileDto request
        )
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(
                    new ApiResponseDto { Success = false, Message = "Dữ liệu không hợp lệ" }
                );
            }

            var result = await _authService.UpdateProfileAsync(userId, request);

            if (result.Success)
            {
                return Ok(result);
            }

            return BadRequest(result);
        }

        // Upload avatar - Đơn giản và chắc chắn
        [HttpPost("upload-avatar/{userId}")]
        public async Task<ActionResult> UploadAvatar(int userId, IFormFile file)
        {
            try
            {
                // Validate file
                if (file == null || file.Length == 0)
                {
                    return BadRequest(
                        new { success = false, message = "Không có file được upload" }
                    );
                }

                // Validate file type
                var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif", ".webp" };
                var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
                if (!allowedExtensions.Contains(extension))
                {
                    return BadRequest(
                        new
                        {
                            success = false,
                            message = "Chỉ chấp nhận file ảnh (JPG, PNG, GIF, WebP)",
                        }
                    );
                }

                // Validate file size (max 5MB)
                if (file.Length > 5 * 1024 * 1024)
                {
                    return BadRequest(
                        new { success = false, message = "Kích thước file không được vượt quá 5MB" }
                    );
                }

                // Upload via service
                var result = await _authService.UploadAvatarAsync(userId, file);

                if (result.Success)
                {
                    return Ok(result);
                }

                return BadRequest(result);
            }
            catch (Exception ex)
            {
                return StatusCode(
                    500,
                    new
                    {
                        success = false,
                        message = "Lỗi khi upload avatar",
                        error = ex.Message,
                    }
                );
            }
        }

        // Get avatar image - Serve ảnh qua API
        [HttpGet("avatar/{userId}")]
        [AllowAnonymous]
        public async Task<IActionResult> GetAvatar(int userId)
        {
            try
            {
                var user = await _authService.GetUserProfileAsync(userId);
                if (user == null || string.IsNullOrEmpty(user.AvatarUrl))
                {
                    return NotFound();
                }

                var filePath = Path.Combine(
                    Directory.GetCurrentDirectory(),
                    "wwwroot",
                    user.AvatarUrl.TrimStart('/')
                );

                if (!System.IO.File.Exists(filePath))
                {
                    return NotFound();
                }

                var fileBytes = await System.IO.File.ReadAllBytesAsync(filePath);
                var contentType = GetContentType(filePath);

                return File(fileBytes, contentType);
            }
            catch
            {
                return NotFound();
            }
        }

        private string GetContentType(string filePath)
        {
            var extension = Path.GetExtension(filePath).ToLowerInvariant();
            return extension switch
            {
                ".jpg" or ".jpeg" => "image/jpeg",
                ".png" => "image/png",
                ".gif" => "image/gif",
                ".webp" => "image/webp",
                _ => "application/octet-stream",
            };
        }
    }
}
