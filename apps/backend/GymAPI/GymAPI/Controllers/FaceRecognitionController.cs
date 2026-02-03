using System.Security.Claims;
using System.Text.Json;
using GymAPI.Data;
using GymAPI.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GymAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class FaceRecognitionController : ControllerBase
    {
        private readonly GymDbContext _context;
        private readonly ILogger<FaceRecognitionController> _logger;

        public FaceRecognitionController(
            GymDbContext context,
            ILogger<FaceRecognitionController> logger
        )
        {
            _context = context;
            _logger = logger;
        }

        private int? GetCurrentUserId()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (int.TryParse(userIdClaim, out var userId))
            {
                return userId;
            }
            return null;
        }

        // POST: api/FaceRecognition/register
        [Authorize]
        [HttpPost("register")]
        public async Task<IActionResult> RegisterFaceDescriptor(
            [FromBody] RegisterFaceRequest request
        )
        {
            try
            {
                _logger.LogInformation("RegisterFaceDescriptor called");

                var userId = GetCurrentUserId();
                if (!userId.HasValue)
                {
                    _logger.LogWarning("User not authenticated");
                    return Unauthorized(new { message = "User not authenticated" });
                }

                _logger.LogInformation($"User ID: {userId.Value}");

                var user = await _context.Users.FindAsync(userId.Value);
                if (user == null)
                {
                    _logger.LogWarning($"User {userId.Value} not found");
                    return NotFound(new { message = "User not found" });
                }

                // Validate descriptor (should be 128-dimensional array)
                if (request.Descriptor == null || request.Descriptor.Length != 128)
                {
                    _logger.LogWarning(
                        $"Invalid descriptor length: {request.Descriptor?.Length ?? 0}"
                    );
                    return BadRequest(
                        new { message = "Invalid face descriptor. Must be 128-dimensional array." }
                    );
                }

                // Save descriptor as JSON string
                user.FaceDescriptor = JsonSerializer.Serialize(request.Descriptor);
                user.UpdatedAt = DateTime.UtcNow;

                await _context.SaveChangesAsync();

                _logger.LogInformation($"Face descriptor registered for user {userId}");

                return Ok(
                    new
                    {
                        message = "Face ID đã được đăng ký thành công!",
                        userId = user.UserId,
                        fullName = user.FullName,
                    }
                );
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error registering face descriptor");
                return StatusCode(
                    500,
                    new { message = "Lỗi khi đăng ký Face ID", error = ex.Message }
                );
            }
        }

        // GET: api/FaceRecognition/status
        [Authorize]
        [HttpGet("status")]
        public async Task<IActionResult> GetFaceRegistrationStatus()
        {
            try
            {
                var userId = GetCurrentUserId();
                if (!userId.HasValue)
                {
                    return Unauthorized(new { message = "User not authenticated" });
                }

                var user = await _context.Users.FindAsync(userId.Value);
                if (user == null)
                {
                    return NotFound(new { message = "User not found" });
                }

                return Ok(
                    new
                    {
                        isRegistered = !string.IsNullOrEmpty(user.FaceDescriptor),
                        userId = user.UserId,
                        fullName = user.FullName,
                    }
                );
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking face registration status");
                return StatusCode(500, new { message = "Lỗi khi kiểm tra trạng thái Face ID" });
            }
        }

        // POST: api/FaceRecognition/recognize
        [HttpPost("recognize")]
        public async Task<IActionResult> RecognizeFace([FromBody] RecognizeFaceRequest request)
        {
            try
            {
                // Get all users with face descriptors
                var users = await _context
                    .Users.Where(u => u.FaceDescriptor != null && u.Status == "ACTIVE")
                    .Select(u => new
                    {
                        u.UserId,
                        u.FullName,
                        u.MembershipId,
                        u.MembershipType,
                        u.AvatarUrl,
                        u.FaceDescriptor,
                    })
                    .ToListAsync();

                var faces = users
                    .Select(u => new
                    {
                        userId = u.UserId,
                        fullName = u.FullName,
                        membershipId = u.MembershipId,
                        membershipType = u.MembershipType,
                        avatarUrl = u.AvatarUrl,
                        descriptor = JsonSerializer.Deserialize<float[]>(u.FaceDescriptor!),
                    })
                    .ToList();

                return Ok(new { faces });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error recognizing face");
                return StatusCode(500, new { message = "Lỗi khi nhận diện khuôn mặt" });
            }
        }

        // GET: api/FaceRecognition/faces - Get all registered faces
        [HttpGet("faces")]
        public async Task<IActionResult> GetAllFaces()
        {
            try
            {
                _logger.LogInformation("GetAllFaces called");

                // Get all users with face descriptors
                var users = await _context
                    .Users.Where(u => u.FaceDescriptor != null && u.Status == "ACTIVE")
                    .Select(u => new
                    {
                        u.UserId,
                        u.FullName,
                        u.MembershipId,
                        u.MembershipType,
                        u.AvatarUrl,
                        u.FaceDescriptor,
                    })
                    .ToListAsync();

                _logger.LogInformation($"Found {users.Count} users with face descriptors");

                var faces = users
                    .Select(u => new
                    {
                        userId = u.UserId,
                        fullName = u.FullName,
                        membershipId = u.MembershipId,
                        membershipType = u.MembershipType,
                        avatarUrl = u.AvatarUrl,
                        descriptor = JsonSerializer.Deserialize<float[]>(u.FaceDescriptor!),
                    })
                    .ToList();

                return Ok(new { faces });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting all faces");
                return StatusCode(500, new { message = "Lỗi khi lấy danh sách khuôn mặt" });
            }
        }

        // POST: api/FaceRecognition/checkin
        [HttpPost("checkin")]
        public async Task<IActionResult> CheckIn([FromBody] CheckInRequest request)
        {
            try
            {
                var user = await _context.Users.FindAsync(request.UserId);
                if (user == null)
                {
                    return NotFound(new { message = "User not found" });
                }

                // Check membership status
                if (user.Status != "ACTIVE")
                {
                    return BadRequest(new { message = "Thẻ hội viên không hoạt động" });
                }

                if (
                    user.MembershipEndDate.HasValue
                    && user.MembershipEndDate.Value < DateTime.UtcNow
                )
                {
                    return BadRequest(new { message = "Thẻ hội viên đã hết hạn" });
                }

                // Log check-in (you can create a CheckIn table if needed)
                _logger.LogInformation(
                    $"User {user.FullName} (ID: {user.UserId}) checked in via Face ID at {DateTime.UtcNow}"
                );

                return Ok(
                    new
                    {
                        message = $"Chào mừng {user.FullName} đến với GymMaster!",
                        userId = user.UserId,
                        fullName = user.FullName,
                        membershipType = user.MembershipType,
                        checkInTime = DateTime.UtcNow,
                    }
                );
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during check-in");
                return StatusCode(500, new { message = "Lỗi khi check-in" });
            }
        }

        // GET: api/FaceRecognition/staff-faces - Get all registered staff faces
        [HttpGet("staff-faces")]
        public async Task<IActionResult> GetAllStaffFaces()
        {
            try
            {
                _logger.LogInformation("GetAllStaffFaces called");

                // Get all staff with face descriptors
                var staff = await _context
                    .Staff.Where(s => s.FaceDescriptor != null && s.Status == "ACTIVE")
                    .Select(s => new
                    {
                        s.StaffId,
                        s.FullName,
                        s.Role,
                        s.AvatarUrl,
                        s.FaceDescriptor,
                    })
                    .ToListAsync();

                _logger.LogInformation($"Found {staff.Count} staff with face descriptors");

                var faces = staff
                    .Select(s => new
                    {
                        staffId = s.StaffId,
                        fullName = s.FullName,
                        role = s.Role,
                        avatarUrl = s.AvatarUrl,
                        descriptor = JsonSerializer.Deserialize<float[]>(s.FaceDescriptor!),
                    })
                    .ToList();

                return Ok(new { faces });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting all staff faces");
                return StatusCode(500, new { message = "Lỗi khi lấy danh sách khuôn mặt staff" });
            }
        }

        // POST: api/FaceRecognition/staff-checkin
        [HttpPost("staff-checkin")]
        public async Task<IActionResult> StaffCheckIn([FromBody] StaffCheckInRequest request)
        {
            try
            {
                var staff = await _context.Staff.FindAsync(request.StaffId);
                if (staff == null)
                {
                    return NotFound(new { message = "Staff not found" });
                }

                // Check staff status
                if (staff.Status != "ACTIVE")
                {
                    return BadRequest(new { message = "Tài khoản staff không hoạt động" });
                }

                // Log check-in
                _logger.LogInformation(
                    $"Staff {staff.FullName} (ID: {staff.StaffId}, Role: {staff.Role}) checked in via Face ID at {DateTime.UtcNow}"
                );

                return Ok(
                    new
                    {
                        message = $"Xin mời vào, {staff.FullName}!",
                        staffId = staff.StaffId,
                        fullName = staff.FullName,
                        role = staff.Role,
                        checkInTime = DateTime.UtcNow,
                    }
                );
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during staff check-in");
                return StatusCode(500, new { message = "Lỗi khi check-in" });
            }
        }

        // POST: api/FaceRecognition/register-staff
        [Authorize]
        [HttpPost("register-staff")]
        public async Task<IActionResult> RegisterStaffFaceDescriptor(
            [FromBody] RegisterFaceRequest request
        )
        {
            try
            {
                _logger.LogInformation("RegisterStaffFaceDescriptor called");

                // Get StaffId from JWT token
                var staffIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (
                    string.IsNullOrEmpty(staffIdClaim)
                    || !int.TryParse(staffIdClaim, out var staffId)
                )
                {
                    _logger.LogWarning("Staff not authenticated or StaffId claim missing");
                    return Unauthorized(new { message = "Staff not authenticated" });
                }

                _logger.LogInformation($"Staff ID from token: {staffId}");

                var staff = await _context.Staff.FindAsync(staffId);
                if (staff == null)
                {
                    _logger.LogWarning($"Staff {staffId} not found");
                    return NotFound(new { message = "Staff not found" });
                }

                // Validate descriptor (should be 128-dimensional array)
                if (request.Descriptor == null || request.Descriptor.Length != 128)
                {
                    _logger.LogWarning(
                        $"Invalid descriptor length: {request.Descriptor?.Length ?? 0}"
                    );
                    return BadRequest(
                        new { message = "Invalid face descriptor. Must be 128-dimensional array." }
                    );
                }

                // Save descriptor as JSON string
                staff.FaceDescriptor = JsonSerializer.Serialize(request.Descriptor);
                staff.UpdatedAt = DateTime.UtcNow;

                await _context.SaveChangesAsync();

                _logger.LogInformation($"Face descriptor registered for staff {staffId}");

                return Ok(
                    new
                    {
                        message = $"Face ID đã được đăng ký thành công cho {staff.FullName}!",
                        staffId = staff.StaffId,
                        fullName = staff.FullName,
                        role = staff.Role,
                    }
                );
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error registering staff face descriptor");
                return StatusCode(
                    500,
                    new { message = "Lỗi khi đăng ký Face ID", error = ex.Message }
                );
            }
        }

        // Test endpoint to verify controller is working
        [HttpGet("test")]
        public IActionResult Test()
        {
            return Ok(new { message = "FaceRecognition controller is working!" });
        }
    }

    // DTOs
    public class RegisterFaceRequest
    {
        public float[] Descriptor { get; set; } = Array.Empty<float>();
    }

    public class RecognizeFaceRequest
    {
        public float[] Descriptor { get; set; } = Array.Empty<float>();
    }

    public class CheckInRequest
    {
        public int UserId { get; set; }
    }

    public class StaffCheckInRequest
    {
        public int StaffId { get; set; }
    }
}
