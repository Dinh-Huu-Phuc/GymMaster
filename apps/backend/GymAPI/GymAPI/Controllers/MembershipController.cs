using System.Security.Claims;
using GymAPI.Data;
using GymAPI.DTOs;
using GymAPI.Models;
using GymAPI.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GymAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class MembershipController : ControllerBase
    {
        private readonly GymDbContext _context;
        private readonly IPaymentService _paymentService;

        public MembershipController(GymDbContext context, IPaymentService paymentService)
        {
            _context = context;
            _paymentService = paymentService;
        }

        // GET: api/Membership/plans
        [HttpGet("plans")]
        public async Task<ActionResult<IEnumerable<MembershipPlanDto>>> GetMembershipPlans()
        {
            var plans = await _context
                .MembershipPlans.Where(p => p.IsActive)
                .Select(p => new MembershipPlanDto
                {
                    Id = p.Id,
                    Name = p.Name,
                    Description = p.Description,
                    Price = p.Price,
                    OriginalPrice = p.OriginalPrice,
                    DiscountPercent = p.DiscountPercent,
                    DurationDays = p.DurationDays,
                    Features = p.Features,
                    IsActive = p.IsActive,
                })
                .ToListAsync();

            return Ok(plans);
        }

        // GET: api/Membership/plans/all (Admin)
        [HttpGet("plans/all")]
        public async Task<ActionResult<IEnumerable<MembershipPlanDto>>> GetAllMembershipPlans()
        {
            var plans = await _context
                .MembershipPlans.Select(p => new MembershipPlanDto
                {
                    Id = p.Id,
                    Name = p.Name,
                    Description = p.Description,
                    Price = p.Price,
                    OriginalPrice = p.OriginalPrice,
                    DiscountPercent = p.DiscountPercent,
                    DurationDays = p.DurationDays,
                    Features = p.Features,
                    IsActive = p.IsActive,
                })
                .ToListAsync();

            return Ok(plans);
        }

        // POST: api/Membership/plans (Admin - Create plan)
        [HttpPost("plans")]
        public async Task<ActionResult<MembershipPlanDto>> CreateMembershipPlan(
            CreateMembershipPlanDto dto
        )
        {
            var plan = new MembershipPlan
            {
                Name = dto.Name,
                Description = dto.Description,
                Price = dto.Price,
                DurationDays = dto.DurationDays,
                Features = dto.Features,
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow,
            };

            _context.MembershipPlans.Add(plan);
            await _context.SaveChangesAsync();

            var result = new MembershipPlanDto
            {
                Id = plan.Id,
                Name = plan.Name,
                Description = plan.Description,
                Price = plan.Price,
                DurationDays = plan.DurationDays,
                Features = plan.Features,
                IsActive = plan.IsActive,
            };

            return CreatedAtAction(nameof(GetMembershipPlans), new { id = plan.Id }, result);
        }

        // PUT: api/Membership/plans/{id} (Admin - Update plan)
        [HttpPut("plans/{id}")]
        public async Task<IActionResult> UpdateMembershipPlan(int id, UpdateMembershipPlanDto dto)
        {
            var plan = await _context.MembershipPlans.FindAsync(id);
            if (plan == null)
            {
                return NotFound("Membership plan not found");
            }

            if (!string.IsNullOrEmpty(dto.Name))
                plan.Name = dto.Name;

            if (!string.IsNullOrEmpty(dto.Description))
                plan.Description = dto.Description;

            if (dto.Price.HasValue)
                plan.Price = dto.Price.Value;

            if (dto.OriginalPrice.HasValue)
                plan.OriginalPrice = dto.OriginalPrice.Value;

            if (dto.DiscountPercent.HasValue)
                plan.DiscountPercent = dto.DiscountPercent.Value;

            if (dto.DurationDays.HasValue)
                plan.DurationDays = dto.DurationDays.Value;

            if (dto.Features != null)
                plan.Features = dto.Features;

            if (dto.IsActive.HasValue)
                plan.IsActive = dto.IsActive.Value;

            plan.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            return NoContent();
        }

        // DELETE: api/Membership/plans/{id} (Admin)
        [HttpDelete("plans/{id}")]
        public async Task<IActionResult> DeleteMembershipPlan(int id)
        {
            var plan = await _context.MembershipPlans.FindAsync(id);
            if (plan == null)
            {
                return NotFound("Membership plan not found");
            }

            // Check if plan has any purchases
            var hasPurchases = await _context.MembershipPurchases.AnyAsync(p =>
                p.MembershipPlanId == id
            );
            if (hasPurchases)
            {
                return BadRequest("Cannot delete membership plan with existing purchases");
            }

            _context.MembershipPlans.Remove(plan);
            await _context.SaveChangesAsync();

            return NoContent();
        }

        // POST: api/Membership/purchase
        [HttpPost("purchase")]
        public async Task<ActionResult<MembershipPurchaseDto>> PurchaseMembership(
            PurchaseMembershipDto dto
        )
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int userId))
            {
                return Unauthorized();
            }

            // Get user
            var user = await _context.Users.FindAsync(userId);
            if (user == null)
            {
                return NotFound("User not found");
            }

            // Get membership plan
            var plan = await _context.MembershipPlans.FindAsync(dto.MembershipPlanId);
            if (plan == null || !plan.IsActive)
            {
                return NotFound("Membership plan not found or inactive");
            }

            // Always start from today - replace existing membership
            DateTime startDate = DateTime.UtcNow;
            DateTime endDate = startDate.AddDays(plan.DurationDays);

            // Create purchase record
            var purchase = new MembershipPurchase
            {
                UserId = userId,
                MembershipPlanId = plan.Id,
                PaidAmount = plan.Price,
                PaymentMethod = dto.PaymentMethod,
                Status = "COMPLETED",
                TransactionId = Guid.NewGuid().ToString(),
                PurchaseDate = DateTime.UtcNow,
                StartDate = startDate,
                EndDate = endDate,
                Notes = dto.Notes,
            };

            _context.MembershipPurchases.Add(purchase);

            // Update user membership info
            user.MembershipType = plan.Name;
            user.MembershipPrice = plan.Price;
            user.MembershipStartDate = startDate;
            user.MembershipEndDate = endDate;
            user.Status = "ACTIVE";
            user.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            var result = new MembershipPurchaseDto
            {
                Id = purchase.Id,
                UserId = userId,
                UserName = user.FullName,
                MembershipPlanId = plan.Id,
                MembershipPlanName = plan.Name,
                PaidAmount = purchase.PaidAmount,
                PaymentMethod = purchase.PaymentMethod,
                Status = purchase.Status,
                TransactionId = purchase.TransactionId,
                PurchaseDate = purchase.PurchaseDate,
                StartDate = purchase.StartDate,
                EndDate = purchase.EndDate,
                Notes = purchase.Notes,
            };

            return CreatedAtAction(nameof(GetMyPurchases), new { id = purchase.Id }, result);
        }

        // POST: api/Membership/purchase-momo
        [HttpPost("purchase-momo")]
        public async Task<ActionResult> PurchaseMembershipWithMomo(PurchaseMembershipDto dto)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int userId))
            {
                return Unauthorized();
            }

            // Get user
            var user = await _context.Users.FindAsync(userId);
            if (user == null)
            {
                return NotFound("User not found");
            }

            // Get membership plan
            var plan = await _context.MembershipPlans.FindAsync(dto.MembershipPlanId);
            if (plan == null || !plan.IsActive)
            {
                return NotFound("Membership plan not found or inactive");
            }

            // Always start from today - replace existing membership
            DateTime startDate = DateTime.UtcNow;
            DateTime endDate = startDate.AddDays(plan.DurationDays);

            Console.WriteLine(
                $"🔵 [MembershipController] New membership from {startDate:yyyy-MM-dd} to {endDate:yyyy-MM-dd}"
            );

            // Create pending purchase record
            var purchase = new MembershipPurchase
            {
                UserId = userId,
                MembershipPlanId = plan.Id,
                PaidAmount = plan.Price,
                PaymentMethod = "MOMO",
                Status = "PENDING", // Will be updated after payment callback
                TransactionId = Guid.NewGuid().ToString(),
                PurchaseDate = DateTime.UtcNow,
                StartDate = startDate,
                EndDate = endDate,
                Notes = dto.Notes,
            };

            _context.MembershipPurchases.Add(purchase);
            await _context.SaveChangesAsync();

            try
            {
                // Create MoMo payment URL
                var returnUrl =
                    $"http://localhost:4200/member/membership-renewal?purchaseId={purchase.Id}";
                var orderInfo = $"Gia han goi tap {plan.Name}";

                var paymentUrl = await _paymentService.CreateMomoPaymentUrl(
                    purchase.Id,
                    plan.Price,
                    orderInfo,
                    returnUrl
                );

                Console.WriteLine(
                    $"🔵 [MembershipController] Created MoMo payment URL for purchase {purchase.Id}"
                );

                return Ok(new { paymentUrl = paymentUrl, purchaseId = purchase.Id });
            }
            catch (Exception ex)
            {
                Console.WriteLine(
                    $"❌ [MembershipController] Error creating MoMo payment: {ex.Message}"
                );

                // Delete the pending purchase since payment URL creation failed
                _context.MembershipPurchases.Remove(purchase);
                await _context.SaveChangesAsync();

                return BadRequest(
                    new
                    {
                        message = "Không thể tạo link thanh toán MoMo. Vui lòng thử lại sau.",
                        error = ex.Message,
                    }
                );
            }
        }

        // GET: api/Membership/momo-callback
        [HttpGet("momo-callback")]
        public async Task<IActionResult> MomoCallback(
            [FromQuery] Dictionary<string, string> queryParams
        )
        {
            Console.WriteLine($"🔵 [MembershipController] MoMo callback received");
            Console.WriteLine(
                $"🔵 Query params: {string.Join(", ", queryParams.Select(kv => $"{kv.Key}={kv.Value}"))}"
            );

            // Get purchaseId from orderId (format: ORDER_123_...)
            var orderId = queryParams.GetValueOrDefault("orderId", "");
            var resultCode = queryParams.GetValueOrDefault("resultCode", "");
            var transId = queryParams.GetValueOrDefault("transId", "");

            Console.WriteLine(
                $"🔵 OrderId: {orderId}, ResultCode: {resultCode}, TransId: {transId}"
            );

            // Extract purchase ID from orderId
            int purchaseId = 0;
            if (orderId.StartsWith("ORDER_"))
            {
                var parts = orderId.Split('_');
                if (parts.Length >= 2)
                {
                    int.TryParse(parts[1], out purchaseId);
                }
            }

            if (purchaseId == 0)
            {
                return BadRequest("Invalid order ID");
            }

            var purchase = await _context
                .MembershipPurchases.Include(p => p.User)
                .Include(p => p.MembershipPlan)
                .FirstOrDefaultAsync(p => p.Id == purchaseId);

            if (purchase == null)
            {
                Console.WriteLine($"❌ Purchase {purchaseId} not found");
                return NotFound("Purchase not found");
            }

            Console.WriteLine(
                $"🔵 Purchase found: Id={purchase.Id}, Status={purchase.Status}, Created={purchase.PurchaseDate}"
            );

            // CRITICAL: Verify signature to prevent fake callbacks
            var isValidSignature = _paymentService.VerifyMomoCallback(queryParams);
            if (!isValidSignature)
            {
                Console.WriteLine($"❌ Invalid MoMo signature! Possible fake callback.");
                return BadRequest("Invalid signature");
            }
            Console.WriteLine($"✅ MoMo signature verified");

            // CRITICAL: Check if transaction ID is valid (not the temporary one we created)
            if (string.IsNullOrEmpty(transId))
            {
                Console.WriteLine(
                    $"❌ No transaction ID from MoMo! User probably backed out without paying."
                );
                return BadRequest("No transaction ID");
            }
            Console.WriteLine($"✅ Transaction ID present: {transId}");

            // Check payment result
            if (resultCode == "0") // Success
            {
                // CRITICAL: Only update if purchase is still PENDING
                if (purchase.Status != "PENDING")
                {
                    Console.WriteLine(
                        $"⚠️ Purchase {purchaseId} already processed (Status: {purchase.Status})"
                    );
                    return Redirect(
                        $"http://localhost:4200/member/membership-renewal?success=true&purchaseId={purchaseId}"
                    );
                }

                // Update purchase status
                purchase.Status = "COMPLETED";
                purchase.TransactionId = transId; // Use real transaction ID from MoMo

                // Update user membership
                var user = purchase.User;
                if (user != null)
                {
                    Console.WriteLine(
                        $"🔵 [MembershipController] Updating user {user.UserId} membership:"
                    );
                    Console.WriteLine(
                        $"   Old: {user.MembershipType} ({user.MembershipStartDate:yyyy-MM-dd} - {user.MembershipEndDate:yyyy-MM-dd})"
                    );

                    user.MembershipType = purchase.MembershipPlan!.Name;
                    user.MembershipPrice = purchase.PaidAmount;
                    user.MembershipStartDate = purchase.StartDate;
                    user.MembershipEndDate = purchase.EndDate;
                    user.Status = "ACTIVE";
                    user.UpdatedAt = DateTime.UtcNow;

                    Console.WriteLine(
                        $"   New: {user.MembershipType} ({user.MembershipStartDate:yyyy-MM-dd} - {user.MembershipEndDate:yyyy-MM-dd})"
                    );
                }

                await _context.SaveChangesAsync();

                Console.WriteLine(
                    $"✅ [MembershipController] Purchase {purchaseId} completed successfully - User membership updated"
                );

                // Redirect to success page
                return Redirect(
                    $"http://localhost:4200/member/membership-renewal?success=true&purchaseId={purchaseId}"
                );
            }
            else
            {
                // Payment failed
                purchase.Status = "FAILED";
                await _context.SaveChangesAsync();

                Console.WriteLine($"❌ [MembershipController] Purchase {purchaseId} failed");

                // Redirect to failure page
                return Redirect(
                    $"http://localhost:4200/member/membership-renewal?success=false&purchaseId={purchaseId}"
                );
            }
        }

        // GET: api/Membership/my-purchases
        [HttpGet("my-purchases")]
        public async Task<ActionResult<IEnumerable<MembershipPurchaseDto>>> GetMyPurchases()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int userId))
            {
                return Unauthorized();
            }

            var purchases = await _context
                .MembershipPurchases.Include(p => p.User)
                .Include(p => p.MembershipPlan)
                .Where(p => p.UserId == userId)
                .OrderByDescending(p => p.PurchaseDate)
                .Select(p => new MembershipPurchaseDto
                {
                    Id = p.Id,
                    UserId = p.UserId,
                    UserName = p.User!.FullName,
                    MembershipPlanId = p.MembershipPlanId,
                    MembershipPlanName = p.MembershipPlan!.Name,
                    PaidAmount = p.PaidAmount,
                    PaymentMethod = p.PaymentMethod,
                    Status = p.Status,
                    TransactionId = p.TransactionId,
                    PurchaseDate = p.PurchaseDate,
                    StartDate = p.StartDate,
                    EndDate = p.EndDate,
                    Notes = p.Notes,
                })
                .ToListAsync();

            return Ok(purchases);
        }

        // GET: api/Membership/purchases (Admin - All purchases)
        [HttpGet("purchases")]
        public async Task<ActionResult<IEnumerable<MembershipPurchaseDto>>> GetAllPurchases()
        {
            var purchases = await _context
                .MembershipPurchases.Include(p => p.User)
                .Include(p => p.MembershipPlan)
                .OrderByDescending(p => p.PurchaseDate)
                .Select(p => new MembershipPurchaseDto
                {
                    Id = p.Id,
                    UserId = p.UserId,
                    UserName = p.User!.FullName,
                    MembershipPlanId = p.MembershipPlanId,
                    MembershipPlanName = p.MembershipPlan!.Name,
                    PaidAmount = p.PaidAmount,
                    PaymentMethod = p.PaymentMethod,
                    Status = p.Status,
                    TransactionId = p.TransactionId,
                    PurchaseDate = p.PurchaseDate,
                    StartDate = p.StartDate,
                    EndDate = p.EndDate,
                    Notes = p.Notes,
                })
                .ToListAsync();

            return Ok(purchases);
        }

        // PUT: api/Membership/purchases/{id}/status (Admin - Update purchase status)
        [HttpPut("purchases/{id}/status")]
        public async Task<IActionResult> UpdatePurchaseStatus(
            int id,
            [FromBody] UpdatePurchaseStatusDto dto
        )
        {
            var purchase = await _context
                .MembershipPurchases.Include(p => p.User)
                .Include(p => p.MembershipPlan)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (purchase == null)
            {
                return NotFound("Purchase not found");
            }

            var oldStatus = purchase.Status;
            purchase.Status = dto.Status;

            // If status changed to COMPLETED or Active, update user membership
            if ((dto.Status == "COMPLETED" || dto.Status == "Active") && purchase.User != null)
            {
                var user = purchase.User;
                user.MembershipType = purchase.MembershipPlan!.Name;
                user.MembershipPrice = purchase.PaidAmount;
                user.MembershipStartDate = purchase.StartDate;
                user.MembershipEndDate = purchase.EndDate;
                user.Status = "ACTIVE";
                user.UpdatedAt = DateTime.UtcNow;

                Console.WriteLine(
                    $"✅ [MembershipController] Updated user {user.UserId} membership due to status change from {oldStatus} to {dto.Status}"
                );
            }

            // If status changed to Cancelled or Expired, update user status
            if ((dto.Status == "Cancelled" || dto.Status == "Expired") && purchase.User != null)
            {
                var user = purchase.User;
                user.Status = "INACTIVE";
                user.UpdatedAt = DateTime.UtcNow;

                Console.WriteLine(
                    $"✅ [MembershipController] Set user {user.UserId} to INACTIVE due to status change to {dto.Status}"
                );
            }

            await _context.SaveChangesAsync();

            Console.WriteLine(
                $"✅ [MembershipController] Purchase {id} status updated from {oldStatus} to {dto.Status}"
            );

            return NoContent();
        }

        // PUT: api/Membership/purchases/{id}/cancel (Admin - Cancel purchase)
        [HttpPut("purchases/{id}/cancel")]
        public async Task<IActionResult> CancelPurchase(int id)
        {
            var purchase = await _context
                .MembershipPurchases.Include(p => p.User)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (purchase == null)
            {
                return NotFound("Purchase not found");
            }

            if (purchase.Status == "Cancelled")
            {
                return BadRequest("Purchase is already cancelled");
            }

            purchase.Status = "Cancelled";

            // Update user status to inactive
            if (purchase.User != null)
            {
                purchase.User.Status = "INACTIVE";
                purchase.User.UpdatedAt = DateTime.UtcNow;
            }

            await _context.SaveChangesAsync();

            Console.WriteLine($"✅ [MembershipController] Purchase {id} cancelled");

            return NoContent();
        }
    }
}
