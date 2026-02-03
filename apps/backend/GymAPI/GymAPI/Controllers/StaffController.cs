using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using GymAPI.DTOs;
using GymAPI.Services;
using System.Security.Claims;

namespace GymAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class StaffController : ControllerBase
    {
        private readonly IStaffService _staffService;

        public StaffController(IStaffService staffService)
        {
            _staffService = staffService;
        }

        // POST: api/Staff/login
        [HttpPost("login")]
        public async Task<ActionResult<StaffLoginResponseDto>> Login([FromBody] StaffLoginDto loginDto)
        {
            try
            {
                var result = await _staffService.LoginAsync(loginDto);
                
                if (result == null)
                {
                    return Unauthorized(new { message = "Username hoặc mật khẩu không đúng" });
                }

                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        // GET: api/Staff
        [HttpGet]
        public async Task<ActionResult<List<StaffDto>>> GetAllStaff()
        {
            try
            {
                var staff = await _staffService.GetAllStaffAsync();
                return Ok(staff);
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        // GET: api/Staff/{id}
        [HttpGet("{id}")]
        public async Task<ActionResult<StaffDto>> GetStaffById(int id)
        {
            try
            {
                var staff = await _staffService.GetStaffByIdAsync(id);
                
                if (staff == null)
                {
                    return NotFound(new { message = "Không tìm thấy nhân viên" });
                }

                return Ok(staff);
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        // GET: api/Staff/username/{username}
        [HttpGet("username/{username}")]
        public async Task<ActionResult<StaffDto>> GetStaffByUsername(string username)
        {
            try
            {
                var staff = await _staffService.GetStaffByUsernameAsync(username);
                
                if (staff == null)
                {
                    return NotFound(new { message = "Không tìm thấy nhân viên" });
                }

                return Ok(staff);
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        // POST: api/Staff
        [HttpPost]
        public async Task<ActionResult<StaffDto>> CreateStaff([FromBody] CreateStaffDto createDto)
        {
            try
            {
                var staff = await _staffService.CreateStaffAsync(createDto);
                return CreatedAtAction(nameof(GetStaffById), new { id = staff.StaffId }, staff);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        // PUT: api/Staff/{id}
        [HttpPut("{id}")]
        public async Task<ActionResult<StaffDto>> UpdateStaff(int id, [FromBody] UpdateStaffDto updateDto)
        {
            try
            {
                var staff = await _staffService.UpdateStaffAsync(id, updateDto);
                
                if (staff == null)
                {
                    return NotFound(new { message = "Không tìm thấy nhân viên" });
                }

                return Ok(staff);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        // DELETE: api/Staff/{id}
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteStaff(int id)
        {
            try
            {
                var result = await _staffService.DeleteStaffAsync(id);
                
                if (!result)
                {
                    return NotFound(new { message = "Không tìm thấy nhân viên" });
                }

                return NoContent();
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        // POST: api/Staff/{id}/change-password
        [HttpPost("{id}/change-password")]
        public async Task<IActionResult> ChangePassword(int id, [FromBody] ChangePasswordDto changePasswordDto)
        {
            try
            {
                var result = await _staffService.ChangePasswordAsync(id, changePasswordDto);
                
                if (!result)
                {
                    return NotFound(new { message = "Không tìm thấy nhân viên" });
                }

                return Ok(new { message = "Đổi mật khẩu thành công" });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        // GET: api/Staff/check-username/{username}
        [HttpGet("check-username/{username}")]
        public async Task<ActionResult<bool>> CheckUsernameExists(string username)
        {
            try
            {
                var exists = await _staffService.UsernameExistsAsync(username);
                return Ok(new { exists });
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        // GET: api/Staff/check-email/{email}
        [HttpGet("check-email/{email}")]
        public async Task<ActionResult<bool>> CheckEmailExists(string email)
        {
            try
            {
                var exists = await _staffService.EmailExistsAsync(email);
                return Ok(new { exists });
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        // GET: api/Staff/me (Get current logged-in staff info)
        [HttpGet("me")]
        [Authorize]
        public async Task<ActionResult<StaffDto>> GetCurrentStaff()
        {
            try
            {
                var staffIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(staffIdClaim) || !int.TryParse(staffIdClaim, out int staffId))
                {
                    return Unauthorized();
                }

                var staff = await _staffService.GetStaffByIdAsync(staffId);
                
                if (staff == null)
                {
                    return NotFound(new { message = "Không tìm thấy nhân viên" });
                }

                return Ok(staff);
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        // GET: api/Staff/me/stats (Get current PT statistics)
        [HttpGet("me/stats")]
        [Authorize]
        public async Task<ActionResult<PTStatsDto>> GetMyStats()
        {
            try
            {
                var staffIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(staffIdClaim) || !int.TryParse(staffIdClaim, out int staffId))
                {
                    return Unauthorized();
                }

                var stats = await _staffService.GetPTStatsAsync(staffId);
                
                // Always return stats, even if empty (when staff has no trainer)
                return Ok(stats);
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        // POST: api/Staff/link-trainer
        // Liên kết Staff với Trainer (tự động 2 chiều)
        [HttpPost("link-trainer")]
        public async Task<IActionResult> LinkStaffToTrainer([FromBody] LinkStaffTrainerDto dto)
        {
            try
            {
                var result = await _staffService.LinkStaffToTrainerAsync(dto.StaffId, dto.TrainerId);
                
                if (!result.Success)
                {
                    return BadRequest(new { message = result.Message });
                }

                return Ok(new { 
                    message = result.Message,
                    staffId = dto.StaffId,
                    trainerId = dto.TrainerId
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }
    }
}
