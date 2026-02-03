using Microsoft.EntityFrameworkCore;
using GymAPI.Data;
using GymAPI.Models;

namespace GymAPI.Services
{
    public class RatingService : IRatingService
    {
        private readonly GymDbContext _context;
        private readonly INotificationService _notificationService;

        public RatingService(GymDbContext context, INotificationService notificationService)
        {
            _context = context;
            _notificationService = notificationService;
        }

        public async Task<RatingResult> SaveRatingAsync(int bookingId, int userId, int rating, string? review)
        {
            try
            {
                // Validate rating is between 1 and 5
                if (rating < 1 || rating > 5)
                {
                    return new RatingResult
                    {
                        Success = false,
                        Message = "Rating must be between 1 and 5"
                    };
                }

                // 1. Validate booking exists
                var booking = await _context.PTBookings
                    .Include(b => b.Rating)
                    .FirstOrDefaultAsync(b => b.Id == bookingId);

                if (booking == null)
                {
                    return new RatingResult
                    {
                        Success = false,
                        Message = "Booking not found"
                    };
                }

                // 2. Validate booking belongs to member
                if (booking.UserId != userId)
                {
                    return new RatingResult
                    {
                        Success = false,
                        Message = "Cannot rate another member's booking"
                    };
                }

                // 3. Validate booking status is "Completed"
                if (booking.Status != "Completed")
                {
                    return new RatingResult
                    {
                        Success = false,
                        Message = "Can only rate completed bookings"
                    };
                }

                // 4. Check for duplicate ratings
                if (booking.Rating != null)
                {
                    return new RatingResult
                    {
                        Success = false,
                        Message = "Booking has already been rated"
                    };
                }

                // 5. Save rating to PTRating table
                var ptRating = new PTRating
                {
                    BookingId = bookingId,
                    UserId = userId,
                    TrainerId = booking.TrainerId,
                    Rating = rating,
                    Review = review,
                    CreatedAt = DateTime.UtcNow
                };

                _context.PTRatings.Add(ptRating);
                
                // Save the rating first so it's included in the average calculation
                await _context.SaveChangesAsync();

                // ✅ Send notification to PT about new rating
                Console.WriteLine($"🔔 [RatingService] Creating rating notification for PT");
                try
                {
                    await _notificationService.CreatePTRatingNotificationForTrainerAsync(ptRating.Id);
                    Console.WriteLine($"✅ [RatingService] PT rating notification created successfully");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"❌ [RatingService] Error creating PT rating notification: {ex.Message}");
                }

                // 6. Recalculate PT average rating (after saving the new rating)
                var newAverageRating = await CalculateAverageRatingAsync(booking.TrainerId);

                // 7. Update PT table with new average
                var trainer = await _context.Trainers.FindAsync(booking.TrainerId);
                if (trainer != null)
                {
                    trainer.AverageRating = newAverageRating;
                    trainer.TotalRatings = await _context.PTRatings
                        .CountAsync(r => r.TrainerId == booking.TrainerId);
                    
                    // Save the trainer updates
                    await _context.SaveChangesAsync();
                }

                // 8. Return result
                return new RatingResult
                {
                    Success = true,
                    Message = "Rating submitted successfully",
                    NewAverageRating = newAverageRating
                };
            }
            catch (Exception ex)
            {
                return new RatingResult
                {
                    Success = false,
                    Message = $"An error occurred while saving the rating: {ex.Message}"
                };
            }
        }

        public async Task<decimal> CalculateAverageRatingAsync(int trainerId)
        {
            // Query all ratings for PT
            var ratings = await _context.PTRatings
                .Where(r => r.TrainerId == trainerId)
                .Select(r => r.Rating)
                .ToListAsync();

            // Calculate mean
            if (ratings.Count == 0)
            {
                return 0.0m;
            }

            var average = ratings.Average();
            
            // Return average rounded to 2 decimal places
            return Math.Round((decimal)average, 2);
        }
    }
}
