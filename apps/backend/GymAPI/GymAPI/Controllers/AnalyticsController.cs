using GymAPI.Data;
using GymAPI.DTOs;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GymAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AnalyticsController : ControllerBase
    {
        private readonly GymDbContext _context;
        private readonly ILogger<AnalyticsController> _logger;

        public AnalyticsController(GymDbContext context, ILogger<AnalyticsController> logger)
        {
            _context = context;
            _logger = logger;
        }

        // GET: api/Analytics/commissions
        [HttpGet("commissions")]
        public async Task<ActionResult<RevenueStatisticsDto>> GetCommissionStatistics(
            [FromQuery] DateTime? startDate,
            [FromQuery] DateTime? endDate
        )
        {
            try
            {
                var query = _context.Commissions.AsQueryable();

                if (startDate.HasValue)
                    query = query.Where(c => c.CreatedAt >= startDate.Value);

                if (endDate.HasValue)
                    query = query.Where(c => c.CreatedAt <= endDate.Value);

                var commissions = await query
                    .Include(c => c.Booking)
                        .ThenInclude(b => b!.Trainer)
                    .ToListAsync();

                var totalRevenue = commissions.Sum(c => c.PTCommission);
                var totalCount = commissions.Count;

                var details = commissions
                    .Select(c => new RevenueDetailDto
                    {
                        Id = c.Id,
                        Date = c.CreatedAt,
                        Amount = c.PTCommission,
                        Description = $"Hoa hồng PT: {c.Booking?.Trainer?.Name ?? "N/A"}",
                        Type = "Commission",
                        Status = "Completed",
                    })
                    .ToList();

                return Ok(
                    new RevenueStatisticsDto
                    {
                        TotalRevenue = totalRevenue,
                        TotalCount = totalCount,
                        Details = details,
                    }
                );
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting commission statistics");
                return StatusCode(
                    500,
                    new { message = "An error occurred while getting commission statistics" }
                );
            }
        }

        // GET: api/Analytics/orders
        [HttpGet("orders")]
        public async Task<ActionResult<RevenueStatisticsDto>> GetOrderStatistics(
            [FromQuery] DateTime? startDate,
            [FromQuery] DateTime? endDate
        )
        {
            try
            {
                var query = _context.Orders.AsQueryable();

                if (startDate.HasValue)
                    query = query.Where(o => o.CreatedAt >= startDate.Value);

                if (endDate.HasValue)
                    query = query.Where(o => o.CreatedAt <= endDate.Value);

                var orders = await query.ToListAsync();

                var totalRevenue = orders.Sum(o => o.TotalAmount);
                var totalCount = orders.Count;

                var details = orders
                    .Select(o => new RevenueDetailDto
                    {
                        Id = o.OrderId,
                        Date = o.CreatedAt,
                        Amount = o.TotalAmount,
                        Description = $"Đơn hàng #{o.OrderId} - {o.CustomerName}",
                        Type = "Order",
                        Status = o.Status,
                    })
                    .ToList();

                return Ok(
                    new RevenueStatisticsDto
                    {
                        TotalRevenue = totalRevenue,
                        TotalCount = totalCount,
                        Details = details,
                    }
                );
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting order statistics");
                return StatusCode(
                    500,
                    new { message = "An error occurred while getting order statistics" }
                );
            }
        }

        // GET: api/Analytics/memberships
        [HttpGet("memberships")]
        public async Task<ActionResult<RevenueStatisticsDto>> GetMembershipStatistics(
            [FromQuery] DateTime? startDate,
            [FromQuery] DateTime? endDate
        )
        {
            try
            {
                var query = _context.MembershipPurchases.AsQueryable();

                if (startDate.HasValue)
                    query = query.Where(m => m.PurchaseDate >= startDate.Value);

                if (endDate.HasValue)
                    query = query.Where(m => m.PurchaseDate <= endDate.Value);

                var memberships = await query
                    .Include(m => m.User)
                    .Include(m => m.MembershipPlan)
                    .ToListAsync();

                var totalRevenue = memberships.Sum(m => m.PaidAmount);
                var totalCount = memberships.Count;

                var details = memberships
                    .Select(m => new RevenueDetailDto
                    {
                        Id = m.Id,
                        Date = m.PurchaseDate,
                        Amount = m.PaidAmount,
                        Description =
                            $"Gói tập: {m.MembershipPlan?.Name ?? "N/A"} - {m.User?.FullName ?? "N/A"}",
                        Type = "Membership",
                        Status = m.Status,
                    })
                    .ToList();

                return Ok(
                    new RevenueStatisticsDto
                    {
                        TotalRevenue = totalRevenue,
                        TotalCount = totalCount,
                        Details = details,
                    }
                );
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting membership statistics");
                return StatusCode(
                    500,
                    new { message = "An error occurred while getting membership statistics" }
                );
            }
        }
    }
}
