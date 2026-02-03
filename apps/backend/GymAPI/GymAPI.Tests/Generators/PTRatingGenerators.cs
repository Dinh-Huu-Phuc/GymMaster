using FsCheck;
using GymAPI.Models;

namespace GymAPI.Tests.PropertyTests
{
    public static class PTRatingGenerators
    {
        public static Arbitrary<PTRating> PTRating()
        {
            return Gen.Fresh(() =>
            {
                var rating = new PTRating
                {
                    Id = Gen.Choose(1, 10000).Sample(0, 1).First(),
                    BookingId = Gen.Choose(1, 1000).Sample(0, 1).First(),
                    UserId = Gen.Choose(1, 1000).Sample(0, 1).First(),
                    TrainerId = Gen.Choose(1, 100).Sample(0, 1).First(),
                    Rating = Gen.Choose(1, 5).Sample(0, 1).First(), // Valid rating range 1-5
                    Review = Gen.Elements(
                        "Great session!",
                        "Very helpful trainer",
                        "Excellent workout",
                        null, // Review is optional
                        "Good experience",
                        "Highly recommend"
                    ).Sample(0, 1).First(),
                    CreatedAt = System.DateTime.UtcNow
                };

                return rating;
            }).ToArbitrary();
        }

        public static Arbitrary<User> User()
        {
            return Gen.Fresh(() => new User
            {
                UserId = Gen.Choose(1, 1000).Sample(0, 1).First(),
                Email = Gen.Elements(
                    "user1@test.com",
                    "user2@test.com",
                    "member@gym.com",
                    "test@example.com"
                ).Sample(0, 1).First(),
                PasswordHash = "hashedpassword",
                FullName = Gen.Elements(
                    "John Doe",
                    "Jane Smith",
                    "Test User",
                    "Member Name"
                ).Sample(0, 1).First(),
                Phone = Gen.Elements(
                    "0123456789",
                    "0987654321",
                    "0111222333"
                ).Sample(0, 1).First(),
                DateOfBirth = System.DateTime.UtcNow.AddYears(-25),
                Gender = Gen.Elements("Male", "Female", "Other").Sample(0, 1).First(),
                MembershipId = Gen.Choose(1000, 9999).Sample(0, 1).First().ToString(),
                MembershipType = Gen.Elements("STARTER", "ELITE PRO", "ROYAL VIP").Sample(0, 1).First(),
                MembershipStartDate = System.DateTime.UtcNow.AddMonths(-6),
                MembershipEndDate = System.DateTime.UtcNow.AddMonths(6),
                Status = "ACTIVE"
            }).ToArbitrary();
        }

        public static Arbitrary<Trainer> Trainer()
        {
            return Gen.Fresh(() => new Trainer
            {
                Id = Gen.Choose(1, 100).Sample(0, 1).First(),
                Name = Gen.Elements(
                    "Trainer John",
                    "Coach Sarah",
                    "PT Mike",
                    "Trainer Lisa"
                ).Sample(0, 1).First(),
                Specialization = Gen.Elements(
                    "Strength Training",
                    "Cardio",
                    "Yoga",
                    "CrossFit"
                ).Sample(0, 1).First(),
                Bio = "Experienced personal trainer",
                Rating = 5.0m,
                IsAvailable = true,
                AverageRating = 0.0m,
                TotalRatings = 0
            }).ToArbitrary();
        }

        public static Arbitrary<PTBooking> PTBooking()
        {
            return Gen.Fresh(() =>
            {
                var bookingDate = Gen.Choose(-30, 30)
                    .Select(days => System.DateTime.UtcNow.AddDays(days))
                    .Sample(0, 1).First();

                return new PTBooking
                {
                    Id = Gen.Choose(1, 1000).Sample(0, 1).First(),
                    UserId = Gen.Choose(1, 1000).Sample(0, 1).First(),
                    TrainerId = Gen.Choose(1, 100).Sample(0, 1).First(),
                    BookingDate = bookingDate,
                    StartTime = new TimeSpan(Gen.Choose(8, 18).Sample(0, 1).First(), 0, 0),
                    EndTime = new TimeSpan(Gen.Choose(9, 19).Sample(0, 1).First(), 0, 0),
                    Status = "Completed", // For rating tests, we need completed bookings
                    CreatedAt = System.DateTime.UtcNow
                };
            }).ToArbitrary();
        }
    }
}
