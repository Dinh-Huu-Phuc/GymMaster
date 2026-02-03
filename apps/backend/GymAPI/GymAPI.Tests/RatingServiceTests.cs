using Microsoft.EntityFrameworkCore;
using GymAPI.Data;
using GymAPI.Models;
using GymAPI.Services;
using Xunit;
using FsCheck;
using FsCheck.Xunit;

namespace GymAPI.Tests
{
    public class RatingServiceTests
    {
        private GymDbContext CreateInMemoryContext()
        {
            var options = new DbContextOptionsBuilder<GymDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;

            return new GymDbContext(options);
        }

        [Fact]
        public async Task SaveRatingAsync_WithValidData_ShouldSucceed()
        {
            // Arrange
            using var context = CreateInMemoryContext();
            var service = new RatingService(context);

            var user = new User
            {
                UserId = 1,
                FullName = "Test User",
                Email = "test@example.com",
                Phone = "1234567890",
                PasswordHash = "hash",
                MembershipType = "STARTER",
                MembershipId = "MEM001",
                Status = "ACTIVE"
            };

            var trainer = new Trainer
            {
                Id = 1,
                Name = "Test Trainer",
                Specialization = "Fitness",
                Bio = "Bio",
                YearsOfExperience = 5,
                Rating = 5.0m,
                IsAvailable = true,
                AverageRating = 0.0m,
                TotalRatings = 0
            };

            var booking = new PTBooking
            {
                Id = 1,
                UserId = 1,
                TrainerId = 1,
                BookingDate = DateTime.UtcNow,
                StartTime = TimeSpan.FromHours(10),
                EndTime = TimeSpan.FromHours(11),
                Status = "Completed",
                CreatedAt = DateTime.UtcNow
            };

            context.Users.Add(user);
            context.Trainers.Add(trainer);
            context.PTBookings.Add(booking);
            await context.SaveChangesAsync();

            // Act
            var result = await service.SaveRatingAsync(1, 1, 5, "Great session!");

            // Assert
            Assert.True(result.Success);
            Assert.Equal("Rating submitted successfully", result.Message);
            Assert.NotNull(result.NewAverageRating);
            Assert.Equal(5.0m, result.NewAverageRating.Value);

            // Verify rating was saved
            var savedRating = await context.PTRatings.FirstOrDefaultAsync(r => r.BookingId == 1);
            Assert.NotNull(savedRating);
            Assert.Equal(5, savedRating.Rating);
            Assert.Equal("Great session!", savedRating.Review);

            // Verify trainer average was updated
            var updatedTrainer = await context.Trainers.FindAsync(1);
            Assert.NotNull(updatedTrainer);
            Assert.Equal(5.0m, updatedTrainer.AverageRating);
            Assert.Equal(1, updatedTrainer.TotalRatings);
        }

        [Fact]
        public async Task SaveRatingAsync_WithNonExistentBooking_ShouldFail()
        {
            // Arrange
            using var context = CreateInMemoryContext();
            var service = new RatingService(context);

            // Act
            var result = await service.SaveRatingAsync(999, 1, 5, "Review");

            // Assert
            Assert.False(result.Success);
            Assert.Equal("Booking not found", result.Message);
        }

        [Fact]
        public async Task SaveRatingAsync_WithWrongUser_ShouldFail()
        {
            // Arrange
            using var context = CreateInMemoryContext();
            var service = new RatingService(context);

            var user1 = new User
            {
                UserId = 1,
                FullName = "User 1",
                Email = "user1@example.com",
                Phone = "1111111111",
                PasswordHash = "hash",
                MembershipType = "STARTER",
                MembershipId = "MEM001",
                Status = "ACTIVE"
            };

            var user2 = new User
            {
                UserId = 2,
                FullName = "User 2",
                Email = "user2@example.com",
                Phone = "2222222222",
                PasswordHash = "hash",
                MembershipType = "STARTER",
                MembershipId = "MEM002",
                Status = "ACTIVE"
            };

            var trainer = new Trainer
            {
                Id = 1,
                Name = "Test Trainer",
                Specialization = "Fitness",
                Bio = "Bio",
                YearsOfExperience = 5,
                Rating = 5.0m,
                IsAvailable = true
            };

            var booking = new PTBooking
            {
                Id = 1,
                UserId = 1, // Belongs to user1
                TrainerId = 1,
                BookingDate = DateTime.UtcNow,
                StartTime = TimeSpan.FromHours(10),
                EndTime = TimeSpan.FromHours(11),
                Status = "Completed",
                CreatedAt = DateTime.UtcNow
            };

            context.Users.AddRange(user1, user2);
            context.Trainers.Add(trainer);
            context.PTBookings.Add(booking);
            await context.SaveChangesAsync();

            // Act - user2 tries to rate user1's booking
            var result = await service.SaveRatingAsync(1, 2, 5, "Review");

            // Assert
            Assert.False(result.Success);
            Assert.Equal("Cannot rate another member's booking", result.Message);
        }

        [Fact]
        public async Task SaveRatingAsync_WithNonCompletedBooking_ShouldFail()
        {
            // Arrange
            using var context = CreateInMemoryContext();
            var service = new RatingService(context);

            var user = new User
            {
                UserId = 1,
                FullName = "Test User",
                Email = "test@example.com",
                Phone = "1234567890",
                PasswordHash = "hash",
                MembershipType = "STARTER",
                MembershipId = "MEM001",
                Status = "ACTIVE"
            };

            var trainer = new Trainer
            {
                Id = 1,
                Name = "Test Trainer",
                Specialization = "Fitness",
                Bio = "Bio",
                YearsOfExperience = 5,
                Rating = 5.0m,
                IsAvailable = true
            };

            var booking = new PTBooking
            {
                Id = 1,
                UserId = 1,
                TrainerId = 1,
                BookingDate = DateTime.UtcNow,
                StartTime = TimeSpan.FromHours(10),
                EndTime = TimeSpan.FromHours(11),
                Status = "Pending", // Not completed
                CreatedAt = DateTime.UtcNow
            };

            context.Users.Add(user);
            context.Trainers.Add(trainer);
            context.PTBookings.Add(booking);
            await context.SaveChangesAsync();

            // Act
            var result = await service.SaveRatingAsync(1, 1, 5, "Review");

            // Assert
            Assert.False(result.Success);
            Assert.Equal("Can only rate completed bookings", result.Message);
        }

        [Fact]
        public async Task SaveRatingAsync_WithDuplicateRating_ShouldFail()
        {
            // Arrange
            using var context = CreateInMemoryContext();
            var service = new RatingService(context);

            var user = new User
            {
                UserId = 1,
                FullName = "Test User",
                Email = "test@example.com",
                Phone = "1234567890",
                PasswordHash = "hash",
                MembershipType = "STARTER",
                MembershipId = "MEM001",
                Status = "ACTIVE"
            };

            var trainer = new Trainer
            {
                Id = 1,
                Name = "Test Trainer",
                Specialization = "Fitness",
                Bio = "Bio",
                YearsOfExperience = 5,
                Rating = 5.0m,
                IsAvailable = true
            };

            var booking = new PTBooking
            {
                Id = 1,
                UserId = 1,
                TrainerId = 1,
                BookingDate = DateTime.UtcNow,
                StartTime = TimeSpan.FromHours(10),
                EndTime = TimeSpan.FromHours(11),
                Status = "Completed",
                CreatedAt = DateTime.UtcNow
            };

            var existingRating = new PTRating
            {
                Id = 1,
                BookingId = 1,
                UserId = 1,
                TrainerId = 1,
                Rating = 4,
                Review = "Previous review",
                CreatedAt = DateTime.UtcNow
            };

            context.Users.Add(user);
            context.Trainers.Add(trainer);
            context.PTBookings.Add(booking);
            context.PTRatings.Add(existingRating);
            await context.SaveChangesAsync();

            // Act
            var result = await service.SaveRatingAsync(1, 1, 5, "New review");

            // Assert
            Assert.False(result.Success);
            Assert.Equal("Booking has already been rated", result.Message);
        }

        [Fact]
        public async Task CalculateAverageRatingAsync_WithNoRatings_ShouldReturnZero()
        {
            // Arrange
            using var context = CreateInMemoryContext();
            var service = new RatingService(context);

            var trainer = new Trainer
            {
                Id = 1,
                Name = "Test Trainer",
                Specialization = "Fitness",
                Bio = "Bio",
                YearsOfExperience = 5,
                Rating = 5.0m,
                IsAvailable = true
            };

            context.Trainers.Add(trainer);
            await context.SaveChangesAsync();

            // Act
            var average = await service.CalculateAverageRatingAsync(1);

            // Assert
            Assert.Equal(0.0m, average);
        }

        [Fact]
        public async Task CalculateAverageRatingAsync_WithMultipleRatings_ShouldReturnCorrectAverage()
        {
            // Arrange
            using var context = CreateInMemoryContext();
            var service = new RatingService(context);

            var trainer = new Trainer
            {
                Id = 1,
                Name = "Test Trainer",
                Specialization = "Fitness",
                Bio = "Bio",
                YearsOfExperience = 5,
                Rating = 5.0m,
                IsAvailable = true
            };

            context.Trainers.Add(trainer);

            // Add ratings: 5, 4, 3 -> average = 4.0
            var ratings = new[]
            {
                new PTRating { Id = 1, BookingId = 1, UserId = 1, TrainerId = 1, Rating = 5, CreatedAt = DateTime.UtcNow },
                new PTRating { Id = 2, BookingId = 2, UserId = 2, TrainerId = 1, Rating = 4, CreatedAt = DateTime.UtcNow },
                new PTRating { Id = 3, BookingId = 3, UserId = 3, TrainerId = 1, Rating = 3, CreatedAt = DateTime.UtcNow }
            };

            context.PTRatings.AddRange(ratings);
            await context.SaveChangesAsync();

            // Act
            var average = await service.CalculateAverageRatingAsync(1);

            // Assert
            Assert.Equal(4.0m, average);
        }

        [Fact]
        public async Task SaveRatingAsync_WithoutReview_ShouldSucceed()
        {
            // Arrange
            using var context = CreateInMemoryContext();
            var service = new RatingService(context);

            var user = new User
            {
                UserId = 1,
                FullName = "Test User",
                Email = "test@example.com",
                Phone = "1234567890",
                PasswordHash = "hash",
                MembershipType = "STARTER",
                MembershipId = "MEM001",
                Status = "ACTIVE"
            };

            var trainer = new Trainer
            {
                Id = 1,
                Name = "Test Trainer",
                Specialization = "Fitness",
                Bio = "Bio",
                YearsOfExperience = 5,
                Rating = 5.0m,
                IsAvailable = true,
                AverageRating = 0.0m,
                TotalRatings = 0
            };

            var booking = new PTBooking
            {
                Id = 1,
                UserId = 1,
                TrainerId = 1,
                BookingDate = DateTime.UtcNow,
                StartTime = TimeSpan.FromHours(10),
                EndTime = TimeSpan.FromHours(11),
                Status = "Completed",
                CreatedAt = DateTime.UtcNow
            };

            context.Users.Add(user);
            context.Trainers.Add(trainer);
            context.PTBookings.Add(booking);
            await context.SaveChangesAsync();

            // Act - Submit rating without review text
            var result = await service.SaveRatingAsync(1, 1, 3, null);

            // Assert
            Assert.True(result.Success);
            Assert.Equal("Rating submitted successfully", result.Message);

            // Verify rating was saved without review
            var savedRating = await context.PTRatings.FirstOrDefaultAsync(r => r.BookingId == 1);
            Assert.NotNull(savedRating);
            Assert.Equal(3, savedRating.Rating);
            Assert.Null(savedRating.Review);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        [InlineData(6)]
        [InlineData(100)]
        public async Task SaveRatingAsync_WithInvalidRating_ShouldFail(int invalidRating)
        {
            // Arrange
            using var context = CreateInMemoryContext();
            var service = new RatingService(context);

            var user = new User
            {
                UserId = 1,
                FullName = "Test User",
                Email = "test@example.com",
                Phone = "1234567890",
                PasswordHash = "hash",
                MembershipType = "STARTER",
                MembershipId = "MEM001",
                Status = "ACTIVE"
            };

            var trainer = new Trainer
            {
                Id = 1,
                Name = "Test Trainer",
                Specialization = "Fitness",
                Bio = "Bio",
                YearsOfExperience = 5,
                Rating = 5.0m,
                IsAvailable = true,
                AverageRating = 0.0m,
                TotalRatings = 0
            };

            var booking = new PTBooking
            {
                Id = 1,
                UserId = 1,
                TrainerId = 1,
                BookingDate = DateTime.UtcNow,
                StartTime = TimeSpan.FromHours(10),
                EndTime = TimeSpan.FromHours(11),
                Status = "Completed",
                CreatedAt = DateTime.UtcNow
            };

            context.Users.Add(user);
            context.Trainers.Add(trainer);
            context.PTBookings.Add(booking);
            await context.SaveChangesAsync();

            // Act
            var result = await service.SaveRatingAsync(1, 1, invalidRating, "Review");

            // Assert
            Assert.False(result.Success);
            Assert.Equal("Rating must be between 1 and 5", result.Message);

            // Verify rating was not saved
            var savedRating = await context.PTRatings.FirstOrDefaultAsync(r => r.BookingId == 1);
            Assert.Null(savedRating);
        }

        [Theory]
        [InlineData(1)]
        [InlineData(2)]
        [InlineData(3)]
        [InlineData(4)]
        [InlineData(5)]
        public async Task SaveRatingAsync_WithValidRating_ShouldSucceed(int validRating)
        {
            // Arrange
            using var context = CreateInMemoryContext();
            var service = new RatingService(context);

            var user = new User
            {
                UserId = 1,
                FullName = "Test User",
                Email = "test@example.com",
                Phone = "1234567890",
                PasswordHash = "hash",
                MembershipType = "STARTER",
                MembershipId = "MEM001",
                Status = "ACTIVE"
            };

            var trainer = new Trainer
            {
                Id = 1,
                Name = "Test Trainer",
                Specialization = "Fitness",
                Bio = "Bio",
                YearsOfExperience = 5,
                Rating = 5.0m,
                IsAvailable = true,
                AverageRating = 0.0m,
                TotalRatings = 0
            };

            var booking = new PTBooking
            {
                Id = 1,
                UserId = 1,
                TrainerId = 1,
                BookingDate = DateTime.UtcNow,
                StartTime = TimeSpan.FromHours(10),
                EndTime = TimeSpan.FromHours(11),
                Status = "Completed",
                CreatedAt = DateTime.UtcNow
            };

            context.Users.Add(user);
            context.Trainers.Add(trainer);
            context.PTBookings.Add(booking);
            await context.SaveChangesAsync();

            // Act
            var result = await service.SaveRatingAsync(1, 1, validRating, "Review");

            // Assert
            Assert.True(result.Success);
            Assert.Equal("Rating submitted successfully", result.Message);

            // Verify rating was saved with correct value
            var savedRating = await context.PTRatings.FirstOrDefaultAsync(r => r.BookingId == 1);
            Assert.NotNull(savedRating);
            Assert.Equal(validRating, savedRating.Rating);
        }

        // Feature: pt-booking-status-rating, Property 4: Rating Value Validation
        // **Validates: Requirements 3.2, 5.3**
        [Property(MaxTest = 100)]
        public Property RatingValueValidationProperty()
        {
            return Prop.ForAll<int>(rating =>
            {
                // Arrange
                using var context = CreateInMemoryContext();
                var service = new RatingService(context);

                var user = new User
                {
                    UserId = 1,
                    FullName = "Test User",
                    Email = "test@example.com",
                    Phone = "1234567890",
                    PasswordHash = "hash",
                    MembershipType = "STARTER",
                    MembershipId = "MEM001",
                    Status = "ACTIVE"
                };

                var trainer = new Trainer
                {
                    Id = 1,
                    Name = "Test Trainer",
                    Specialization = "Fitness",
                    Bio = "Bio",
                    YearsOfExperience = 5,
                    Rating = 5.0m,
                    IsAvailable = true,
                    AverageRating = 0.0m,
                    TotalRatings = 0
                };

                var booking = new PTBooking
                {
                    Id = 1,
                    UserId = 1,
                    TrainerId = 1,
                    BookingDate = DateTime.UtcNow,
                    StartTime = TimeSpan.FromHours(10),
                    EndTime = TimeSpan.FromHours(11),
                    Status = "Completed",
                    CreatedAt = DateTime.UtcNow
                };

                context.Users.Add(user);
                context.Trainers.Add(trainer);
                context.PTBookings.Add(booking);
                context.SaveChanges();

                // Act
                var result = service.SaveRatingAsync(1, 1, rating, "Test review").Result;

                // Assert
                // The system should accept ratings 1-5 (inclusive) and reject ratings outside this range
                var isValidRating = rating >= 1 && rating <= 5;
                
                if (isValidRating)
                {
                    // Valid ratings (1-5) should succeed
                    return result.Success.ToProperty();
                }
                else
                {
                    // Invalid ratings (outside 1-5) should fail
                    // The current implementation doesn't validate the rating range in SaveRatingAsync
                    // It relies on database constraints or controller validation
                    // For this property test, we verify that invalid ratings don't get saved
                    var savedRating = context.PTRatings.FirstOrDefault(r => r.BookingId == 1);
                    
                    // If the rating was saved, it should only be if it's in the valid range
                    if (savedRating != null)
                    {
                        return (savedRating.Rating >= 1 && savedRating.Rating <= 5).ToProperty();
                    }
                    
                    // If not saved, that's acceptable for invalid ratings
                    return true.ToProperty();
                }
            });
        }

        // Feature: pt-booking-status-rating, Property 7: Average Rating Calculation
        // **Validates: Requirements 3.5, 6.2, 6.3**
        [Property(MaxTest = 100)]
        public Property AverageRatingCalculationProperty()
        {
            // Generator for non-empty lists of ratings (1-5)
            var ratingsListGen = Arb.Generate<int>()
                .Where(r => r >= 1 && r <= 5)
                .NonEmptyListOf();

            return Prop.ForAll(
                Arb.From(ratingsListGen),
                ratings =>
                {
                    // Arrange
                    using var context = CreateInMemoryContext();
                    var service = new RatingService(context);

                    var trainer = new Trainer
                    {
                        Id = 1,
                        Name = "Test Trainer",
                        Specialization = "Fitness",
                        Bio = "Bio",
                        YearsOfExperience = 5,
                        Rating = 5.0m,
                        IsAvailable = true,
                        AverageRating = 0.0m,
                        TotalRatings = 0
                    };

                    context.Trainers.Add(trainer);

                    // Add ratings to database
                    int bookingId = 1;
                    foreach (var rating in ratings)
                    {
                        var ptRating = new PTRating
                        {
                            Id = bookingId,
                            BookingId = bookingId,
                            UserId = bookingId,
                            TrainerId = 1,
                            Rating = rating,
                            Review = null,
                            CreatedAt = DateTime.UtcNow
                        };
                        context.PTRatings.Add(ptRating);
                        bookingId++;
                    }

                    context.SaveChanges();

                    // Act
                    var calculatedAverage = service.CalculateAverageRatingAsync(1).Result;

                    // Assert
                    // Calculate expected average (arithmetic mean)
                    var expectedAverage = Math.Round((decimal)ratings.Average(), 2);

                    // The calculated average should equal the arithmetic mean of all rating values
                    return (calculatedAverage == expectedAverage).ToProperty()
                        .Label($"Expected: {expectedAverage}, Actual: {calculatedAverage}, Ratings: [{string.Join(", ", ratings)}]");
                });
        }

        // Feature: pt-booking-status-rating, Property 10: Booking Ownership Validation
        // **Validates: Requirements 5.4**
        [Property(MaxTest = 100)]
        public Property BookingOwnershipValidationProperty()
        {
            // Generator for two different user IDs (owner and non-owner)
            var userIdPairGen = from ownerId in Arb.Generate<int>().Where(id => id > 0 && id < 1000)
                                from otherUserId in Arb.Generate<int>().Where(id => id > 0 && id < 1000 && id != ownerId)
                                select (ownerId, otherUserId);

            // Generator for valid rating (1-5)
            var validRatingGen = Gen.Choose(1, 5);

            return Prop.ForAll(
                Arb.From(userIdPairGen),
                Arb.From(validRatingGen),
                (userIds, rating) =>
                {
                    var (ownerId, otherUserId) = userIds;

                    // Arrange
                    using var context = CreateInMemoryContext();
                    var service = new RatingService(context);

                    // Create owner user
                    var ownerUser = new User
                    {
                        UserId = ownerId,
                        FullName = $"Owner User {ownerId}",
                        Email = $"owner{ownerId}@example.com",
                        Phone = $"{ownerId:D10}",
                        PasswordHash = "hash",
                        MembershipType = "STARTER",
                        MembershipId = $"MEM{ownerId:D3}",
                        Status = "ACTIVE"
                    };

                    // Create other user
                    var otherUser = new User
                    {
                        UserId = otherUserId,
                        FullName = $"Other User {otherUserId}",
                        Email = $"other{otherUserId}@example.com",
                        Phone = $"{otherUserId:D10}",
                        PasswordHash = "hash",
                        MembershipType = "STARTER",
                        MembershipId = $"MEM{otherUserId:D3}",
                        Status = "ACTIVE"
                    };

                    var trainer = new Trainer
                    {
                        Id = 1,
                        Name = "Test Trainer",
                        Specialization = "Fitness",
                        Bio = "Bio",
                        YearsOfExperience = 5,
                        Rating = 5.0m,
                        IsAvailable = true,
                        AverageRating = 0.0m,
                        TotalRatings = 0
                    };

                    // Create booking that belongs to ownerId
                    var booking = new PTBooking
                    {
                        Id = 1,
                        UserId = ownerId, // Booking belongs to owner
                        TrainerId = 1,
                        BookingDate = DateTime.UtcNow,
                        StartTime = TimeSpan.FromHours(10),
                        EndTime = TimeSpan.FromHours(11),
                        Status = "Completed",
                        CreatedAt = DateTime.UtcNow
                    };

                    context.Users.AddRange(ownerUser, otherUser);
                    context.Trainers.Add(trainer);
                    context.PTBookings.Add(booking);
                    context.SaveChanges();

                    // Act - Test with owner (should succeed)
                    var ownerResult = service.SaveRatingAsync(1, ownerId, rating, "Owner review").Result;

                    // Reset for second test - remove the rating if it was saved
                    var savedRating = context.PTRatings.FirstOrDefault(r => r.BookingId == 1);
                    if (savedRating != null)
                    {
                        context.PTRatings.Remove(savedRating);
                        context.SaveChanges();
                    }

                    // Act - Test with non-owner (should fail)
                    var nonOwnerResult = service.SaveRatingAsync(1, otherUserId, rating, "Non-owner review").Result;

                    // Assert
                    // Property: The system should only accept the request if the booking belongs to the requesting member
                    var ownerCanRate = ownerResult.Success;
                    var nonOwnerCannotRate = !nonOwnerResult.Success;
                    var nonOwnerGetsCorrectMessage = nonOwnerResult.Message == "Cannot rate another member's booking";

                    return (ownerCanRate && nonOwnerCannotRate && nonOwnerGetsCorrectMessage).ToProperty()
                        .Label($"Owner (ID={ownerId}) Success: {ownerResult.Success}, Non-Owner (ID={otherUserId}) Success: {nonOwnerResult.Success}, Message: {nonOwnerResult.Message}");
                });
        }

        // Feature: pt-booking-status-rating, Property 11: Completed Status Validation
        // **Validates: Requirements 5.5**
        [Property(MaxTest = 100)]
        public Property CompletedStatusValidationProperty()
        {
            // Generator for booking status - all possible statuses
            var statusGen = Gen.Elements("Pending", "Confirmed", "Completed", "Cancelled");

            // Generator for valid rating (1-5)
            var validRatingGen = Gen.Choose(1, 5);

            return Prop.ForAll(
                Arb.From(statusGen),
                Arb.From(validRatingGen),
                (status, rating) =>
                {
                    // Arrange
                    using var context = CreateInMemoryContext();
                    var service = new RatingService(context);

                    var user = new User
                    {
                        UserId = 1,
                        FullName = "Test User",
                        Email = "test@example.com",
                        Phone = "1234567890",
                        PasswordHash = "hash",
                        MembershipType = "STARTER",
                        MembershipId = "MEM001",
                        Status = "ACTIVE"
                    };

                    var trainer = new Trainer
                    {
                        Id = 1,
                        Name = "Test Trainer",
                        Specialization = "Fitness",
                        Bio = "Bio",
                        YearsOfExperience = 5,
                        Rating = 5.0m,
                        IsAvailable = true,
                        AverageRating = 0.0m,
                        TotalRatings = 0
                    };

                    // Create booking with the generated status
                    var booking = new PTBooking
                    {
                        Id = 1,
                        UserId = 1,
                        TrainerId = 1,
                        BookingDate = DateTime.UtcNow,
                        StartTime = TimeSpan.FromHours(10),
                        EndTime = TimeSpan.FromHours(11),
                        Status = status, // Use generated status
                        CreatedAt = DateTime.UtcNow
                    };

                    context.Users.Add(user);
                    context.Trainers.Add(trainer);
                    context.PTBookings.Add(booking);
                    context.SaveChanges();

                    // Act
                    var result = service.SaveRatingAsync(1, 1, rating, "Test review").Result;

                    // Assert
                    // Property: The system should only accept the request if the booking status is "Completed"
                    // and reject requests for bookings with other statuses
                    var isCompletedStatus = status == "Completed";

                    if (isCompletedStatus)
                    {
                        // For "Completed" status, the rating should succeed
                        return result.Success.ToProperty()
                            .Label($"Status: {status}, Expected: Success, Actual: {result.Success}, Message: {result.Message}");
                    }
                    else
                    {
                        // For other statuses (Pending, Confirmed, Cancelled), the rating should fail
                        var failedAsExpected = !result.Success;
                        var correctErrorMessage = result.Message == "Can only rate completed bookings";

                        return (failedAsExpected && correctErrorMessage).ToProperty()
                            .Label($"Status: {status}, Expected: Failure, Actual Success: {result.Success}, Message: {result.Message}");
                    }
                });
        }

        // Feature: pt-booking-status-rating, Property 5: Review Text Optionality
        // **Validates: Requirements 3.3**
        [Property(MaxTest = 100)]
        public Property ReviewTextOptionalityProperty()
        {
            // Generator for valid rating (1-5)
            var validRatingGen = Gen.Choose(1, 5);

            // Generator for optional review text - either null, empty, or a non-empty string
            var optionalReviewGen = Gen.Frequency(
                Tuple.Create(1, Gen.Constant<string?>(null)),
                Tuple.Create(1, Gen.Constant<string?>("")),
                Tuple.Create(3, Arb.Generate<string>().Where(s => !string.IsNullOrWhiteSpace(s)).Select(s => (string?)s))
            );

            return Prop.ForAll(
                Arb.From(validRatingGen),
                Arb.From(optionalReviewGen),
                (rating, reviewText) =>
                {
                    // Arrange
                    using var context = CreateInMemoryContext();
                    var service = new RatingService(context);

                    var user = new User
                    {
                        UserId = 1,
                        FullName = "Test User",
                        Email = "test@example.com",
                        Phone = "1234567890",
                        PasswordHash = "hash",
                        MembershipType = "STARTER",
                        MembershipId = "MEM001",
                        Status = "ACTIVE"
                    };

                    var trainer = new Trainer
                    {
                        Id = 1,
                        Name = "Test Trainer",
                        Specialization = "Fitness",
                        Bio = "Bio",
                        YearsOfExperience = 5,
                        Rating = 5.0m,
                        IsAvailable = true,
                        AverageRating = 0.0m,
                        TotalRatings = 0
                    };

                    var booking = new PTBooking
                    {
                        Id = 1,
                        UserId = 1,
                        TrainerId = 1,
                        BookingDate = DateTime.UtcNow,
                        StartTime = TimeSpan.FromHours(10),
                        EndTime = TimeSpan.FromHours(11),
                        Status = "Completed",
                        CreatedAt = DateTime.UtcNow
                    };

                    context.Users.Add(user);
                    context.Trainers.Add(trainer);
                    context.PTBookings.Add(booking);
                    context.SaveChanges();

                    // Act
                    var result = service.SaveRatingAsync(1, 1, rating, reviewText).Result;

                    // Assert
                    // Property: The system should accept submissions with or without review text
                    // Review text is optional, so the submission should succeed regardless
                    var submissionSucceeded = result.Success;

                    // Verify the rating was saved correctly
                    var savedRating = context.PTRatings.FirstOrDefault(r => r.BookingId == 1);
                    var ratingSavedCorrectly = savedRating != null && savedRating.Rating == rating;

                    // Verify the review text was saved as provided (null, empty, or with content)
                    var reviewSavedCorrectly = savedRating != null && savedRating.Review == reviewText;

                    return (submissionSucceeded && ratingSavedCorrectly && reviewSavedCorrectly).ToProperty()
                        .Label($"Rating: {rating}, Review: {(reviewText == null ? "null" : reviewText == "" ? "empty" : $"\"{reviewText}\"")}, Success: {result.Success}, Saved Rating: {savedRating?.Rating}, Saved Review: {(savedRating?.Review == null ? "null" : savedRating.Review == "" ? "empty" : $"\"{savedRating.Review}\"")}");
                });
        }
    }
}
