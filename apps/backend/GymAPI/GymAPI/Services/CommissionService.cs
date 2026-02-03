using GymAPI.Data;
using GymAPI.DTOs;
using GymAPI.Models;
using Microsoft.EntityFrameworkCore;

namespace GymAPI.Services
{
    public class CommissionService : ICommissionService
    {
        private readonly GymDbContext _context;
        private const decimal GYM_PERCENTAGE = 0.30m;
        private const decimal PT_PERCENTAGE = 0.70m;

        public CommissionService(GymDbContext context)
        {
            _context = context;
        }

        public async Task<CommissionDto> CalculateAndCreateCommissionAsync(int bookingId, int completedByUserId)
        {
            // 1. Load booking with trainer details
            var booking = await _context.PTBookings
                .Include(b => b.Trainer)
                .Include(b => b.User)
                .FirstOrDefaultAsync(b => b.Id == bookingId);

            if (booking == null)
            {
                throw new InvalidOperationException("Booking not found");
            }

            // 2. Validate booking status is "Confirmed" (not yet completed)
            if (booking.Status != "Confirmed")
            {
                throw new InvalidOperationException("Cannot calculate commission: booking must be in Confirmed status (not yet completed)");
            }

            // 3. Validate HourlyRate exists and is positive
            if (!booking.HourlyRate.HasValue || booking.HourlyRate.Value <= 0)
            {
                throw new InvalidOperationException("Cannot complete booking: session price not found");
            }

            // 4. Check for existing commission record (prevent duplicates)
            var existingCommission = await _context.Commissions
                .FirstOrDefaultAsync(c => c.BookingId == bookingId);

            if (existingCommission != null)
            {
                throw new InvalidOperationException("Booking already completed");
            }

            // 5. Calculate commission amounts with 2 decimal precision
            var sessionPrice = booking.HourlyRate.Value;
            var gymRevenue = Math.Round(sessionPrice * GYM_PERCENTAGE, 2);
            var ptCommission = Math.Round(sessionPrice * PT_PERCENTAGE, 2);

            // 6. Validate calculation (PT + Gym = Session Price within rounding tolerance)
            var total = gymRevenue + ptCommission;
            var difference = Math.Abs(total - sessionPrice);
            if (difference > 0.01m)
            {
                // Adjust ptCommission to ensure exact match
                ptCommission = sessionPrice - gymRevenue;
            }

            // 7. Create Commission entity
            var commission = new Commission
            {
                BookingId = bookingId,
                TrainerId = booking.TrainerId,
                SessionPrice = sessionPrice,
                GymRevenue = gymRevenue,
                PTCommission = ptCommission,
                CompletedAt = DateTime.UtcNow,
                CompletedBy = completedByUserId,
                CreatedAt = DateTime.UtcNow
            };

            // 8. Update booking status to "Completed"
            booking.Status = "Completed";

            // 9. Save changes in transaction
            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                _context.Commissions.Add(commission);
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }

            // 10. Return CommissionDto
            var completedByUser = await _context.Users.FindAsync(completedByUserId);
            var completedByName = completedByUser != null ? completedByUser.FullName : "Unknown";

            return new CommissionDto
            {
                Id = commission.Id,
                BookingId = commission.BookingId,
                TrainerId = commission.TrainerId,
                TrainerName = booking.Trainer?.Name ?? "Unknown",
                SessionPrice = commission.SessionPrice,
                GymRevenue = commission.GymRevenue,
                PTCommission = commission.PTCommission,
                CompletedAt = commission.CompletedAt,
                CompletedByName = completedByName
            };
        }

        public async Task<List<CommissionDetailDto>> GetCommissionReportAsync(CommissionFilterDto filter)
        {
            // 1. Query commissions with related booking, trainer, and user data
            var query = _context.Commissions
                .Include(c => c.Booking)
                    .ThenInclude(b => b!.User)
                .Include(c => c.Booking)
                    .ThenInclude(b => b!.Trainer)
                .AsQueryable();

            // 2. Apply date range filter if provided
            if (filter.FromDate.HasValue)
            {
                query = query.Where(c => c.CompletedAt >= filter.FromDate.Value);
            }

            if (filter.ToDate.HasValue)
            {
                // Include the entire day
                var toDateEnd = filter.ToDate.Value.Date.AddDays(1);
                query = query.Where(c => c.CompletedAt < toDateEnd);
            }

            // 3. Apply PT filter if provided
            if (filter.TrainerId.HasValue)
            {
                query = query.Where(c => c.TrainerId == filter.TrainerId.Value);
            }

            // 4. Apply month/year filter if provided
            if (!string.IsNullOrEmpty(filter.Month))
            {
                // Parse "YYYY-MM" format
                var parts = filter.Month.Split('-');
                if (parts.Length == 2 && int.TryParse(parts[0], out int year) && int.TryParse(parts[1], out int month))
                {
                    query = query.Where(c => c.CompletedAt.Year == year && c.CompletedAt.Month == month);
                }
            }

            // 5. Order by CompletedAt descending
            query = query.OrderByDescending(c => c.CompletedAt);

            // 6. Project to CommissionDetailDto
            var result = await query.Select(c => new CommissionDetailDto
            {
                Id = c.Id,
                CompletedAt = c.CompletedAt,
                TrainerName = c.Booking!.Trainer!.Name,
                MemberName = c.Booking.User!.FullName,
                SessionPrice = c.SessionPrice,
                GymRevenue = c.GymRevenue,
                PTCommission = c.PTCommission,
                Status = c.Booking.Status
            }).ToListAsync();

            // 7. Return list
            return result;
        }

        public async Task<List<CommissionByPTDto>> GetCommissionSummaryByPTAsync(CommissionFilterDto filter)
        {
            // 1. Query commissions with trainer data
            var query = _context.Commissions
                .Include(c => c.Booking)
                    .ThenInclude(b => b!.Trainer)
                .AsQueryable();

            // 2. Apply filters (date range, PT, month)
            if (filter.FromDate.HasValue)
            {
                query = query.Where(c => c.CompletedAt >= filter.FromDate.Value);
            }

            if (filter.ToDate.HasValue)
            {
                var toDateEnd = filter.ToDate.Value.Date.AddDays(1);
                query = query.Where(c => c.CompletedAt < toDateEnd);
            }

            if (filter.TrainerId.HasValue)
            {
                query = query.Where(c => c.TrainerId == filter.TrainerId.Value);
            }

            if (!string.IsNullOrEmpty(filter.Month))
            {
                var parts = filter.Month.Split('-');
                if (parts.Length == 2 && int.TryParse(parts[0], out int year) && int.TryParse(parts[1], out int month))
                {
                    query = query.Where(c => c.CompletedAt.Year == year && c.CompletedAt.Month == month);
                }
            }

            // 3. Group by TrainerId
            // 4. Aggregate: Count sessions, Sum SessionPrice, Sum PTCommission
            var result = await query
                .GroupBy(c => new { c.TrainerId, TrainerName = c.Booking!.Trainer!.Name })
                .Select(g => new CommissionByPTDto
                {
                    TrainerId = g.Key.TrainerId,
                    TrainerName = g.Key.TrainerName,
                    TotalSessions = g.Count(),
                    TotalRevenue = g.Sum(c => c.SessionPrice),
                    TotalCommission = g.Sum(c => c.PTCommission)
                })
                // 5. Order by total PTCommission descending
                .OrderByDescending(dto => dto.TotalCommission)
                .ToListAsync();

            // 6. Return list
            return result;
        }

        public async Task<List<CommissionByMonthDto>> GetCommissionSummaryByMonthAsync(CommissionFilterDto filter)
        {
            // 1. Query commissions
            var query = _context.Commissions.AsQueryable();

            // 2. Apply filters (date range, PT)
            if (filter.FromDate.HasValue)
            {
                query = query.Where(c => c.CompletedAt >= filter.FromDate.Value);
            }

            if (filter.ToDate.HasValue)
            {
                var toDateEnd = filter.ToDate.Value.Date.AddDays(1);
                query = query.Where(c => c.CompletedAt < toDateEnd);
            }

            if (filter.TrainerId.HasValue)
            {
                query = query.Where(c => c.TrainerId == filter.TrainerId.Value);
            }

            // 3. Group by Year and Month of CompletedAt
            // 4. Aggregate: Count sessions, Sum SessionPrice, Sum GymRevenue, Sum PTCommission
            var result = await query
                .GroupBy(c => new { c.CompletedAt.Year, c.CompletedAt.Month })
                .Select(g => new CommissionByMonthDto
                {
                    Year = g.Key.Year,
                    Month = g.Key.Month,
                    TotalSessions = g.Count(),
                    TotalRevenue = g.Sum(c => c.SessionPrice),
                    TotalGymRevenue = g.Sum(c => c.GymRevenue),
                    TotalPTCommission = g.Sum(c => c.PTCommission)
                })
                // 5. Order by Year and Month descending
                .OrderByDescending(dto => dto.Year)
                .ThenByDescending(dto => dto.Month)
                .ToListAsync();

            // 6. Return list
            return result;
        }

        public async Task<bool> ValidateBookingForCompletionAsync(int bookingId)
        {
            // 1. Load booking with trainer
            var booking = await _context.PTBookings
                .Include(b => b.Trainer)
                .FirstOrDefaultAsync(b => b.Id == bookingId);

            if (booking == null)
            {
                return false;
            }

            // 2. Check status is "Confirmed" (ready to be completed)
            if (booking.Status != "Confirmed")
            {
                return false;
            }

            // 3. Check HourlyRate exists and > 0
            if (!booking.HourlyRate.HasValue || booking.HourlyRate.Value <= 0)
            {
                return false;
            }

            // 4. Check no existing commission record
            var existingCommission = await _context.Commissions
                .AnyAsync(c => c.BookingId == bookingId);

            if (existingCommission)
            {
                return false;
            }

            // 5. Return validation result
            return true;
        }
    }
}
