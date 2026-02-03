using GymAPI.Data;
using GymAPI.DTOs;
using GymAPI.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GymAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class MembershipDiscountController : ControllerBase
    {
        private readonly GymDbContext _context;

        public MembershipDiscountController(GymDbContext context)
        {
            _context = context;
        }

        // GET: api/MembershipDiscount/plan/{planId}
        [HttpGet("plan/{planId}")]
        public async Task<ActionResult<IEnumerable<MembershipDiscountDto>>> GetDiscountsByPlan(
            int planId
        )
        {
            var discounts = await _context
                .MembershipDiscounts.Include(d => d.MembershipPlan)
                .Include(d => d.User)
                .Where(d => d.MembershipPlanId == planId && d.IsActive)
                .Select(d => new MembershipDiscountDto
                {
                    Id = d.Id,
                    MembershipPlanId = d.MembershipPlanId,
                    MembershipPlanName = d.MembershipPlan!.Name,
                    UserId = d.UserId,
                    UserName = d.User != null ? d.User.FullName : null,
                    UserEmail = d.User != null ? d.User.Email : null,
                    DiscountPercent = d.DiscountPercent,
                    DiscountType = d.DiscountType,
                    Description = d.Description,
                    StartDate = d.StartDate,
                    EndDate = d.EndDate,
                    IsActive = d.IsActive,
                    CreatedAt = d.CreatedAt,
                })
                .ToListAsync();

            return Ok(discounts);
        }

        // GET: api/MembershipDiscount/user/{userId}/plan/{planId}
        [HttpGet("user/{userId}/plan/{planId}")]
        public async Task<ActionResult<MembershipDiscountDto?>> GetUserDiscount(
            int userId,
            int planId
        )
        {
            // Check for specific user discount first
            var userDiscount = await _context
                .MembershipDiscounts.Include(d => d.MembershipPlan)
                .Include(d => d.User)
                .Where(d => d.MembershipPlanId == planId && d.UserId == userId && d.IsActive)
                .OrderByDescending(d => d.DiscountPercent)
                .FirstOrDefaultAsync();

            if (userDiscount != null)
            {
                return Ok(
                    new MembershipDiscountDto
                    {
                        Id = userDiscount.Id,
                        MembershipPlanId = userDiscount.MembershipPlanId,
                        MembershipPlanName = userDiscount.MembershipPlan!.Name,
                        UserId = userDiscount.UserId,
                        UserName = userDiscount.User?.FullName,
                        UserEmail = userDiscount.User?.Email,
                        DiscountPercent = userDiscount.DiscountPercent,
                        DiscountType = userDiscount.DiscountType,
                        Description = userDiscount.Description,
                        StartDate = userDiscount.StartDate,
                        EndDate = userDiscount.EndDate,
                        IsActive = userDiscount.IsActive,
                        CreatedAt = userDiscount.CreatedAt,
                    }
                );
            }

            // Check for all-users discount
            var allUsersDiscount = await _context
                .MembershipDiscounts.Include(d => d.MembershipPlan)
                .Where(d => d.MembershipPlanId == planId && d.UserId == null && d.IsActive)
                .OrderByDescending(d => d.DiscountPercent)
                .FirstOrDefaultAsync();

            if (allUsersDiscount != null)
            {
                return Ok(
                    new MembershipDiscountDto
                    {
                        Id = allUsersDiscount.Id,
                        MembershipPlanId = allUsersDiscount.MembershipPlanId,
                        MembershipPlanName = allUsersDiscount.MembershipPlan!.Name,
                        UserId = null,
                        UserName = "Tất cả users",
                        UserEmail = null,
                        DiscountPercent = allUsersDiscount.DiscountPercent,
                        DiscountType = allUsersDiscount.DiscountType,
                        Description = allUsersDiscount.Description,
                        StartDate = allUsersDiscount.StartDate,
                        EndDate = allUsersDiscount.EndDate,
                        IsActive = allUsersDiscount.IsActive,
                        CreatedAt = allUsersDiscount.CreatedAt,
                    }
                );
            }

            return Ok(null);
        }

        // POST: api/MembershipDiscount/apply-to-users
        [HttpPost("apply-to-users")]
        public async Task<ActionResult> ApplyDiscountToUsers(ApplyDiscountToUsersDto dto)
        {
            var plan = await _context.MembershipPlans.FindAsync(dto.MembershipPlanId);
            if (plan == null)
            {
                return NotFound("Membership plan not found");
            }

            var createdDiscounts = new List<MembershipDiscount>();

            foreach (var userId in dto.UserIds)
            {
                // Check if user exists
                var user = await _context.Users.FindAsync(userId);
                if (user == null)
                    continue;

                // Deactivate existing discounts for this user and plan
                var existingDiscounts = await _context
                    .MembershipDiscounts.Where(d =>
                        d.MembershipPlanId == dto.MembershipPlanId && d.UserId == userId
                    )
                    .ToListAsync();

                foreach (var existing in existingDiscounts)
                {
                    existing.IsActive = false;
                    existing.UpdatedAt = DateTime.UtcNow;
                }

                // Create new discount
                var discount = new MembershipDiscount
                {
                    MembershipPlanId = dto.MembershipPlanId,
                    UserId = userId,
                    DiscountPercent = dto.DiscountPercent,
                    DiscountType = "SPECIFIC",
                    Description = dto.Description,
                    StartDate = dto.StartDate,
                    EndDate = dto.EndDate,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow,
                };

                _context.MembershipDiscounts.Add(discount);
                createdDiscounts.Add(discount);
            }

            await _context.SaveChangesAsync();

            return Ok(
                new
                {
                    success = true,
                    message = $"Đã áp dụng giảm giá {dto.DiscountPercent}% cho {createdDiscounts.Count} users",
                    count = createdDiscounts.Count,
                }
            );
        }

        // POST: api/MembershipDiscount/apply-holiday
        [HttpPost("apply-holiday")]
        public async Task<ActionResult> ApplyHolidayDiscount(ApplyHolidayDiscountDto dto)
        {
            var plan = await _context.MembershipPlans.FindAsync(dto.MembershipPlanId);
            if (plan == null)
            {
                return NotFound("Membership plan not found");
            }

            // Deactivate existing all-users discounts for this plan
            var existingDiscounts = await _context
                .MembershipDiscounts.Where(d =>
                    d.MembershipPlanId == dto.MembershipPlanId && d.UserId == null
                )
                .ToListAsync();

            foreach (var existing in existingDiscounts)
            {
                existing.IsActive = false;
                existing.UpdatedAt = DateTime.UtcNow;
            }

            // Create new holiday discount (applies to all users)
            var discount = new MembershipDiscount
            {
                MembershipPlanId = dto.MembershipPlanId,
                UserId = null, // Null = All users
                DiscountPercent = dto.DiscountPercent,
                DiscountType = "HOLIDAY",
                Description = dto.Description,
                StartDate = dto.StartDate,
                EndDate = dto.EndDate,
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow,
            };

            _context.MembershipDiscounts.Add(discount);
            await _context.SaveChangesAsync();

            return Ok(
                new
                {
                    success = true,
                    message = $"Đã áp dụng giảm giá {dto.DiscountPercent}% cho tất cả users",
                    discountId = discount.Id,
                }
            );
        }

        // DELETE: api/MembershipDiscount/{id}
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteDiscount(int id)
        {
            var discount = await _context.MembershipDiscounts.FindAsync(id);
            if (discount == null)
            {
                return NotFound("Discount not found");
            }

            discount.IsActive = false;
            discount.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            return NoContent();
        }

        // DELETE: api/MembershipDiscount/plan/{planId}/all
        [HttpDelete("plan/{planId}/all")]
        public async Task<IActionResult> DeleteAllDiscountsForPlan(int planId)
        {
            var discounts = await _context
                .MembershipDiscounts.Where(d => d.MembershipPlanId == planId && d.IsActive)
                .ToListAsync();

            foreach (var discount in discounts)
            {
                discount.IsActive = false;
                discount.UpdatedAt = DateTime.UtcNow;
            }

            await _context.SaveChangesAsync();

            return Ok(
                new
                {
                    success = true,
                    message = $"Đã xóa {discounts.Count} giảm giá",
                    count = discounts.Count,
                }
            );
        }
    }
}
