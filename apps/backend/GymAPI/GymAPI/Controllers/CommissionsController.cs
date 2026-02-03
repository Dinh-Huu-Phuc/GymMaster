using System.Security.Claims;
using GymAPI.DTOs;
using GymAPI.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GymAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class CommissionsController : ControllerBase
    {
        private readonly ICommissionService _commissionService;
        private readonly ILogger<CommissionsController> _logger;

        public CommissionsController(
            ICommissionService commissionService,
            ILogger<CommissionsController> logger
        )
        {
            _commissionService = commissionService;
            _logger = logger;
        }

        [HttpPost("complete-booking/{bookingId}")]
        public async Task<ActionResult<CommissionDto>> CompleteBooking(int bookingId)
        {
            try
            {
                // 1. Get current user ID from claims
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (
                    string.IsNullOrEmpty(userIdClaim)
                    || !int.TryParse(userIdClaim, out int completedByUserId)
                )
                {
                    return Unauthorized(new { message = "User not authenticated" });
                }

                // 2. Validate booking can be completed
                var isValid = await _commissionService.ValidateBookingForCompletionAsync(bookingId);
                if (!isValid)
                {
                    return BadRequest(
                        new
                        {
                            message = "Booking cannot be completed. Check booking status, session price, and ensure it hasn't been completed already.",
                        }
                    );
                }

                // 3. Call service to calculate and create commission
                var commission = await _commissionService.CalculateAndCreateCommissionAsync(
                    bookingId,
                    completedByUserId
                );

                // 4. Return 200 OK with commission details
                return Ok(commission);
            }
            catch (InvalidOperationException ex)
            {
                // 5. Handle exceptions: 400 for validation errors
                _logger.LogWarning(
                    ex,
                    "Validation error completing booking {BookingId}",
                    bookingId
                );
                return BadRequest(new { message = ex.Message });
            }
            catch (KeyNotFoundException ex)
            {
                // 404 for not found
                _logger.LogWarning(ex, "Booking {BookingId} not found", bookingId);
                return NotFound(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                // 500 for server errors
                _logger.LogError(ex, "Error completing booking {BookingId}", bookingId);
                return StatusCode(
                    500,
                    new { message = "An error occurred while completing the booking" }
                );
            }
        }

        [HttpGet("report")]
        public async Task<ActionResult<List<CommissionDetailDto>>> GetCommissionReport(
            [FromQuery] CommissionFilterDto filter
        )
        {
            try
            {
                // 1. Call service to get filtered commission report
                var report = await _commissionService.GetCommissionReportAsync(filter);

                // 2. Return 200 OK with list
                return Ok(report);
            }
            catch (Exception ex)
            {
                // 3. Handle exceptions
                _logger.LogError(ex, "Error getting commission report");
                return StatusCode(
                    500,
                    new { message = "An error occurred while generating the report" }
                );
            }
        }

        [HttpGet("summary/by-pt")]
        public async Task<ActionResult<List<CommissionByPTDto>>> GetSummaryByPT(
            [FromQuery] CommissionFilterDto filter
        )
        {
            try
            {
                // 1. Call service to get PT summary
                var summary = await _commissionService.GetCommissionSummaryByPTAsync(filter);

                // 2. Return 200 OK with list
                return Ok(summary);
            }
            catch (Exception ex)
            {
                // 3. Handle exceptions
                _logger.LogError(ex, "Error getting PT summary");
                return StatusCode(
                    500,
                    new { message = "An error occurred while generating the PT summary" }
                );
            }
        }

        [HttpGet("summary/by-month")]
        public async Task<ActionResult<List<CommissionByMonthDto>>> GetSummaryByMonth(
            [FromQuery] CommissionFilterDto filter
        )
        {
            try
            {
                // 1. Call service to get monthly summary
                var summary = await _commissionService.GetCommissionSummaryByMonthAsync(filter);

                // 2. Return 200 OK with list
                return Ok(summary);
            }
            catch (Exception ex)
            {
                // 3. Handle exceptions
                _logger.LogError(ex, "Error getting monthly summary");
                return StatusCode(
                    500,
                    new { message = "An error occurred while generating the monthly summary" }
                );
            }
        }

        [HttpGet("validate-booking/{bookingId}")]
        public async Task<ActionResult<bool>> ValidateBooking(int bookingId)
        {
            try
            {
                // 1. Call service to validate booking
                var isValid = await _commissionService.ValidateBookingForCompletionAsync(bookingId);

                // 2. Return 200 OK with boolean result
                return Ok(isValid);
            }
            catch (Exception ex)
            {
                // 3. Handle exceptions
                _logger.LogError(ex, "Error validating booking {BookingId}", bookingId);
                return StatusCode(
                    500,
                    new { message = "An error occurred while validating the booking" }
                );
            }
        }
    }
}
