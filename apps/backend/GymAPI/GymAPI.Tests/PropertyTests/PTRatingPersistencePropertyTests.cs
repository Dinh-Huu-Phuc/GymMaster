using FsCheck;
using FsCheck.Xunit;
using GymAPI.Data;
using GymAPI.Models;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GymAPI.Tests.PropertyTests
{
    public class PTRatingPersistencePropertyTests
    {
        // Feature: pt-booking-status-rating, Property 6: Rating Persistence Round Trip
        // **Validates: Requirements 3.4**
        [Property(Arbitrary = new[] { typeof(PTRatingGenerators) }, MaxTest = 100)]
        public Property RatingPersistenceRoundTrip_ShouldPreserveAllFields(
            PTRating rating,
            User user,
            Trainer trainer,
            PTBooking booking)
        {
            // Create a new in-memory database for each test iteration
            var options = new DbContextOptionsBuilder<GymDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;

            using var context = new GymDbContext(options);
            context.Database.EnsureCreated();

            // Arrange - Ensure IDs are consistent across related entities
            booking.UserId = user.UserId;
            booking.TrainerId = trainer.Id;
            rating.BookingId = booking.Id;
            rating.UserId = user.UserId;
            rating.TrainerId = trainer.Id;

            // Ensure rating is in valid range (1-5)
            if (rating.Rating < 1 || rating.Rating > 5)
            {
                rating.Rating = Math.Max(1, Math.Min(5, rating.Rating));
            }

            // Add required entities first (to satisfy foreign key constraints)
            context.Users.Add(user);
            context.Trainers.Add(trainer);
            context.PTBookings.Add(booking);
            context.SaveChanges();

            // Act - Save the rating to the database
            context.PTRatings.Add(rating);
            context.SaveChanges();

            // Detach the entity to ensure we're reading from the database
            context.Entry(rating).State = EntityState.Detached;

            // Retrieve the rating from the database
            var retrievedRating = context.PTRatings
                .AsNoTracking()
                .FirstOrDefault(r => r.Id == rating.Id);

            // Assert - Verify all fields match after round trip
            var ratingMatches = retrievedRating != null &&
                retrievedRating.Id == rating.Id &&
                retrievedRating.BookingId == rating.BookingId &&
                retrievedRating.UserId == rating.UserId &&
                retrievedRating.TrainerId == rating.TrainerId &&
                retrievedRating.Rating == rating.Rating &&
                retrievedRating.Review == rating.Review;

            // CreatedAt should be preserved (allowing for minor time differences due to database precision)
            var createdAtMatches = retrievedRating != null &&
                Math.Abs((retrievedRating.CreatedAt - rating.CreatedAt).TotalSeconds) < 1;

            var allFieldsMatch = ratingMatches && createdAtMatches;

            return allFieldsMatch
                .ToProperty()
                .Label($"Rating persistence failed - " +
                       $"Rating: {rating.Rating}, " +
                       $"BookingId: {rating.BookingId}, " +
                       $"UserId: {rating.UserId}, " +
                       $"TrainerId: {rating.TrainerId}, " +
                       $"Review: {rating.Review ?? "null"}, " +
                       $"Retrieved: {retrievedRating != null}, " +
                       $"RatingMatches: {ratingMatches}, " +
                       $"CreatedAtMatches: {createdAtMatches}");
        }
    }
}
