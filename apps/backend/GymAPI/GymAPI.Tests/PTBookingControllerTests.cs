using Xunit;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using GymAPI.Controllers;
using GymAPI.Data;
using GymAPI.Models;
using GymAPI.DTOs;
using GymAPI.Services;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;

namespace GymAPI.Tests
{
    public class PTBookingControllerTests : IDisposable
    {
        private readonly GymDbContext _context;
        private readonly PTBookingController _controller;
        private readonly RatingService _ratingService;

        public PTBookingControllerTests()
        {
            // Create in-memory database
            var options = new DbContextOptionsBuilder<GymDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;

            _context = new GymDbContext(options);
            _ratingService = new RatingService(_context);
            _controller = new PTBookingController(_context, _ratingService);

            // Seed test data
            SeedTestData();
        }

        private void SeedTestData()
        {
            // Create test user
            var user = new User
            {
                UserId = 1,
                FullName = "Test User",
                Email = "test@example.com",
                PasswordHash = "hash",
                Phone = "1234567890",
                DateOfBirth = DateTime.UtcNow.AddYears(-25),
                Gender = "Male",
                MembershipType = "STARTER",
                MembershipPrice = 500000
            };
            _context.Users.Add(user);

            // Create test trainer
            var trainer = new Trainer
            {
                Id = 1,
                Name = "Test Trainer",
                Specialization = "Fitness",
                Bio = "Test bio",
                YearsOfExperience = 5,
                Rating = 4.5m,
                IsAvailable = true
            };
            _context.Trainers.Add(trainer);

            // Create test booking without rating
            var bookingWithoutRating = new PTBooking
            {
                Id = 1,
                UserId = 1,
                TrainerId = 1,
                BookingDate = DateTime.UtcNow.AddDays(1),
                StartTime = new TimeSpan(10, 0, 0),
                EndTime = new TimeSpan(11, 0, 0),
                Status = "Completed",
                CreatedAt = DateTime.UtcNow
            };
            _context.PTBookings.Add(bookingWithoutRating);

            // Create test booking with rating
            var bookingWithRating = new PTBooking
            {
                Id = 2,
                UserId = 1,
                TrainerId = 1,
                BookingDate = DateTime.UtcNow.AddDays(-1),
                StartTime = new TimeSpan(14, 0, 0),
                EndTime = new TimeSpan(15, 0, 0),
                Status = "Completed",
                CreatedAt = DateTime.UtcNow.AddDays(-2)
            };
            _context.PTBookings.Add(bookingWithRating);

            // Create rating for second booking
            var rating = new PTRating
            {
                Id = 1,
                BookingId = 2,
                UserId = 1,
                TrainerId = 1,
                Rating = 5,
                Review = "Excellent trainer!",
                CreatedAt = DateTime.UtcNow.AddDays(-1)
            };
            _context.PTRatings.Add(rating);

            _context.SaveChanges();
        }

        [Fact]
        public async Task GetMyBookings_ReturnsBookingsWithRatingInfo()
        {
            // Arrange
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, "1")
            };
            var identity = new ClaimsIdentity(claims, "TestAuthType");
            var claimsPrincipal = new ClaimsPrincipal(identity);
            _controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = claimsPrincipal }
            };

            // Act
            var result = await _controller.GetMyBookings();

            // Assert
            var okResult = Assert.IsType<OkObjectResult>(result.Result);
            var bookings = Assert.IsAssignableFrom<IEnumerable<PTBookingDto>>(okResult.Value);
            var bookingList = bookings.ToList();

            Assert.Equal(2, bookingList.Count);

            // Check booking without rating
            var bookingWithoutRating = bookingList.FirstOrDefault(b => b.Id == 1);
            Assert.NotNull(bookingWithoutRating);
            Assert.False(bookingWithoutRating.HasRated);
            Assert.Null(bookingWithoutRating.Rating);

            // Check booking with rating
            var bookingWithRating = bookingList.FirstOrDefault(b => b.Id == 2);
            Assert.NotNull(bookingWithRating);
            Assert.True(bookingWithRating.HasRated);
            Assert.NotNull(bookingWithRating.Rating);
            Assert.Equal(5, bookingWithRating.Rating.Rating);
            Assert.Equal("Excellent trainer!", bookingWithRating.Rating.Review);
        }

        [Fact]
        public async Task GetMyBookings_HasRatedFlag_ReflectsRatingExistence()
        {
            // Arrange
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, "1")
            };
            var identity = new ClaimsIdentity(claims, "TestAuthType");
            var claimsPrincipal = new ClaimsPrincipal(identity);
            _controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = claimsPrincipal }
            };

            // Act
            var result = await _controller.GetMyBookings();

            // Assert
            var okResult = Assert.IsType<OkObjectResult>(result.Result);
            var bookings = Assert.IsAssignableFrom<IEnumerable<PTBookingDto>>(okResult.Value);
            
            foreach (var booking in bookings)
            {
                // HasRated should be true if and only if Rating is not null
                Assert.Equal(booking.Rating != null, booking.HasRated);
            }
        }

        [Fact]
        public async Task GetMyBookings_RatingDto_ContainsAllRequiredFields()
        {
            // Arrange
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, "1")
            };
            var identity = new ClaimsIdentity(claims, "TestAuthType");
            var claimsPrincipal = new ClaimsPrincipal(identity);
            _controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = claimsPrincipal }
            };

            // Act
            var result = await _controller.GetMyBookings();

            // Assert
            var okResult = Assert.IsType<OkObjectResult>(result.Result);
            var bookings = Assert.IsAssignableFrom<IEnumerable<PTBookingDto>>(okResult.Value);
            var bookingWithRating = bookings.FirstOrDefault(b => b.HasRated);

            Assert.NotNull(bookingWithRating);
            Assert.NotNull(bookingWithRating.Rating);
            Assert.True(bookingWithRating.Rating.Id > 0);
            Assert.Equal(bookingWithRating.Id, bookingWithRating.Rating.BookingId);
            Assert.InRange(bookingWithRating.Rating.Rating, 1, 5);
            Assert.NotNull(bookingWithRating.Rating.Review);
            Assert.True(bookingWithRating.Rating.CreatedAt <= DateTime.UtcNow);
        }

        [Fact]
        public async Task RateBooking_InvalidRating_ReturnsBadRequest()
        {
            // Arrange
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, "1")
            };
            var identity = new ClaimsIdentity(claims, "TestAuthType");
            var claimsPrincipal = new ClaimsPrincipal(identity);
            _controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = claimsPrincipal }
            };

            var request = new RatingRequest
            {
                Rating = 6, // Invalid rating (not 1-5)
                Review = "Test review"
            };

            // Act
            var result = await _controller.RateBooking(1, request);

            // Assert
            var badRequestResult = Assert.IsType<BadRequestObjectResult>(result.Result);
            var response = Assert.IsType<RatingResponse>(badRequestResult.Value);
            Assert.False(response.Success);
            Assert.Contains("between 1 and 5", response.Message);
        }

        [Fact]
        public async Task RateBooking_BookingNotCompleted_ReturnsBadRequest()
        {
            // Arrange
            // Create a booking with "Pending" status
            var pendingBooking = new PTBooking
            {
                Id = 3,
                UserId = 1,
                TrainerId = 1,
                BookingDate = DateTime.UtcNow.AddDays(2),
                StartTime = new TimeSpan(9, 0, 0),
                EndTime = new TimeSpan(10, 0, 0),
                Status = "Pending",
                CreatedAt = DateTime.UtcNow
            };
            _context.PTBookings.Add(pendingBooking);
            _context.SaveChanges();

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, "1")
            };
            var identity = new ClaimsIdentity(claims, "TestAuthType");
            var claimsPrincipal = new ClaimsPrincipal(identity);
            _controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = claimsPrincipal }
            };

            var request = new RatingRequest
            {
                Rating = 5,
                Review = "Test review"
            };

            // Act
            var result = await _controller.RateBooking(3, request);

            // Assert
            var badRequestResult = Assert.IsType<BadRequestObjectResult>(result.Result);
            var response = Assert.IsType<RatingResponse>(badRequestResult.Value);
            Assert.False(response.Success);
            Assert.Contains("completed", response.Message.ToLower());
        }

        [Fact]
        public async Task RateBooking_UnauthorizedAccess_ReturnsForbidden()
        {
            // Arrange
            // Create a booking for user 2
            var user2 = new User
            {
                UserId = 2,
                FullName = "Another User",
                Email = "another@example.com",
                PasswordHash = "hash",
                Phone = "0987654321",
                DateOfBirth = DateTime.UtcNow.AddYears(-30),
                Gender = "Female",
                MembershipType = "PREMIUM",
                MembershipPrice = 1000000
            };
            _context.Users.Add(user2);

            var otherUserBooking = new PTBooking
            {
                Id = 4,
                UserId = 2,
                TrainerId = 1,
                BookingDate = DateTime.UtcNow.AddDays(-2),
                StartTime = new TimeSpan(11, 0, 0),
                EndTime = new TimeSpan(12, 0, 0),
                Status = "Completed",
                CreatedAt = DateTime.UtcNow.AddDays(-3)
            };
            _context.PTBookings.Add(otherUserBooking);
            _context.SaveChanges();

            // User 1 tries to rate user 2's booking
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, "1")
            };
            var identity = new ClaimsIdentity(claims, "TestAuthType");
            var claimsPrincipal = new ClaimsPrincipal(identity);
            _controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = claimsPrincipal }
            };

            var request = new RatingRequest
            {
                Rating = 5,
                Review = "Test review"
            };

            // Act
            var result = await _controller.RateBooking(4, request);

            // Assert
            var forbiddenResult = Assert.IsType<ObjectResult>(result.Result);
            Assert.Equal(403, forbiddenResult.StatusCode);
            var response = Assert.IsType<RatingResponse>(forbiddenResult.Value);
            Assert.False(response.Success);
            Assert.Contains("another member", response.Message);
        }

        [Fact]
        public async Task RateBooking_BookingNotFound_ReturnsNotFound()
        {
            // Arrange
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, "1")
            };
            var identity = new ClaimsIdentity(claims, "TestAuthType");
            var claimsPrincipal = new ClaimsPrincipal(identity);
            _controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = claimsPrincipal }
            };

            var request = new RatingRequest
            {
                Rating = 5,
                Review = "Test review"
            };

            // Act
            var result = await _controller.RateBooking(999, request); // Non-existent booking ID

            // Assert
            var notFoundResult = Assert.IsType<NotFoundObjectResult>(result.Result);
            var response = Assert.IsType<RatingResponse>(notFoundResult.Value);
            Assert.False(response.Success);
            Assert.Contains("not found", response.Message);
        }

        [Fact]
        public async Task RateBooking_DuplicateRating_ReturnsConflict()
        {
            // Arrange
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, "1")
            };
            var identity = new ClaimsIdentity(claims, "TestAuthType");
            var claimsPrincipal = new ClaimsPrincipal(identity);
            _controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = claimsPrincipal }
            };

            var request = new RatingRequest
            {
                Rating = 4,
                Review = "Another review"
            };

            // Act - Try to rate booking 2 which already has a rating
            var result = await _controller.RateBooking(2, request);

            // Assert
            var conflictResult = Assert.IsType<ConflictObjectResult>(result.Result);
            var response = Assert.IsType<RatingResponse>(conflictResult.Value);
            Assert.False(response.Success);
            Assert.Contains("already been rated", response.Message);
        }

        public void Dispose()
        {
            _context.Database.EnsureDeleted();
            _context.Dispose();
        }
    }
}
