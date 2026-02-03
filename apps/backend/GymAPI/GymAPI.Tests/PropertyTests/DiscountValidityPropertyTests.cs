using FsCheck;
using FsCheck.Xunit;
using GymAPI.Models;
using GymAPI.Services;

namespace GymAPI.Tests.PropertyTests
{
    public class DiscountValidityPropertyTests
    {
        private readonly PricingService _pricingService;

        public DiscountValidityPropertyTests()
        {
            _pricingService = new PricingService();
        }

        [Property(Arbitrary = new[] { typeof(DiscountValidityGenerators) })]
        public Property DiscountValidityAssessment_ShouldOnlyReturnActiveDiscounts(Product product, DateTime currentDate)
        {
            // Feature: ecommerce-store, Property 9: Discount Validity Assessment
            // **Validates: Requirements 4.3**
            
            // Arrange - Ensure valid base price
            if (product.BasePrice < 0)
                product.BasePrice = Math.Abs(product.BasePrice);

            // Act
            var activeDiscount = _pricingService.GetActiveDiscount(product, currentDate);

            // Assert
            if (activeDiscount != null)
            {
                // If a discount is returned, it must be valid (within date range and positive percentage)
                var isWithinDateRange = currentDate >= activeDiscount.StartDate && currentDate <= activeDiscount.EndDate;
                var hasValidPercentage = activeDiscount.DiscountPercent > 0;
                
                return (isWithinDateRange && hasValidPercentage)
                    .ToProperty()
                    .Label($"Active discount validation failed: " +
                           $"CurrentDate={currentDate}, StartDate={activeDiscount.StartDate}, " +
                           $"EndDate={activeDiscount.EndDate}, DiscountPercent={activeDiscount.DiscountPercent}");
            }
            else
            {
                // If no discount is returned, verify that no valid discounts exist
                var hasValidDiscount = product.Discounts?.Any(d => 
                    d != null &&
                    currentDate >= d.StartDate && 
                    currentDate <= d.EndDate &&
                    d.DiscountPercent > 0) ?? false;
                
                return (!hasValidDiscount)
                    .ToProperty()
                    .Label($"No active discount should exist but found valid discount. CurrentDate={currentDate}");
            }
        }

        [Property(Arbitrary = new[] { typeof(DiscountValidityGenerators) })]
        public Property DiscountValidityAssessment_ShouldIgnoreExpiredDiscounts(Product product, DateTime currentDate)
        {
            // Feature: ecommerce-store, Property 9: Discount Validity Assessment
            // **Validates: Requirements 4.3**
            
            // Arrange - Add expired discount
            var expiredDiscount = new Discount
            {
                Id = 999,
                DiscountPercent = 0.2f, // 20% discount
                StartDate = currentDate.AddDays(-30),
                EndDate = currentDate.AddDays(-1) // Expired yesterday
            };
            
            product.Discounts = product.Discounts?.ToList() ?? new List<Discount>();
            ((List<Discount>)product.Discounts).Add(expiredDiscount);

            if (product.BasePrice < 0)
                product.BasePrice = Math.Abs(product.BasePrice);

            // Act
            var activeDiscount = _pricingService.GetActiveDiscount(product, currentDate);

            // Assert - Should not return the expired discount
            var doesNotReturnExpiredDiscount = activeDiscount?.Id != expiredDiscount.Id;
            
            return doesNotReturnExpiredDiscount
                .ToProperty()
                .Label($"Should not return expired discount. " +
                       $"Returned discount ID: {activeDiscount?.Id}, Expired discount ID: {expiredDiscount.Id}");
        }

        [Property(Arbitrary = new[] { typeof(DiscountValidityGenerators) })]
        public Property DiscountValidityAssessment_ShouldIgnoreFutureDiscounts(Product product, DateTime currentDate)
        {
            // Feature: ecommerce-store, Property 9: Discount Validity Assessment
            // **Validates: Requirements 4.3**
            
            // Arrange - Add future discount
            var futureDiscount = new Discount
            {
                Id = 888,
                DiscountPercent = 0.3f, // 30% discount
                StartDate = currentDate.AddDays(1), // Starts tomorrow
                EndDate = currentDate.AddDays(30)
            };
            
            product.Discounts = product.Discounts?.ToList() ?? new List<Discount>();
            ((List<Discount>)product.Discounts).Add(futureDiscount);

            if (product.BasePrice < 0)
                product.BasePrice = Math.Abs(product.BasePrice);

            // Act
            var activeDiscount = _pricingService.GetActiveDiscount(product, currentDate);

            // Assert - Should not return the future discount
            var doesNotReturnFutureDiscount = activeDiscount?.Id != futureDiscount.Id;
            
            return doesNotReturnFutureDiscount
                .ToProperty()
                .Label($"Should not return future discount. " +
                       $"Returned discount ID: {activeDiscount?.Id}, Future discount ID: {futureDiscount.Id}");
        }

        [Property(Arbitrary = new[] { typeof(DiscountValidityGenerators) })]
        public Property DiscountValidityAssessment_ShouldIgnoreZeroOrNegativeDiscounts(Product product, DateTime currentDate)
        {
            // Feature: ecommerce-store, Property 9: Discount Validity Assessment
            // **Validates: Requirements 4.3**
            
            // Arrange - Add invalid discount with zero/negative percentage
            var invalidDiscount = new Discount
            {
                Id = 777,
                DiscountPercent = Gen.Choose(-50, 0).Select(x => (float)x / 100).Sample(0, 1).First(), // Zero or negative
                StartDate = currentDate.AddDays(-1),
                EndDate = currentDate.AddDays(1) // Valid date range but invalid percentage
            };
            
            product.Discounts = product.Discounts?.ToList() ?? new List<Discount>();
            ((List<Discount>)product.Discounts).Add(invalidDiscount);

            if (product.BasePrice < 0)
                product.BasePrice = Math.Abs(product.BasePrice);

            // Act
            var activeDiscount = _pricingService.GetActiveDiscount(product, currentDate);

            // Assert - Should not return the invalid discount
            var doesNotReturnInvalidDiscount = activeDiscount?.Id != invalidDiscount.Id;
            
            return doesNotReturnInvalidDiscount
                .ToProperty()
                .Label($"Should not return invalid discount with percentage {invalidDiscount.DiscountPercent}. " +
                       $"Returned discount ID: {activeDiscount?.Id}, Invalid discount ID: {invalidDiscount.Id}");
        }

        [Property(Arbitrary = new[] { typeof(DiscountValidityGenerators) })]
        public Property DiscountValidityAssessment_ShouldHandleBoundaryDates(Product product)
        {
            // Feature: ecommerce-store, Property 9: Discount Validity Assessment
            // **Validates: Requirements 4.3**
            
            // Arrange - Create discount with specific dates
            var baseDate = DateTime.UtcNow.Date;
            var discount = new Discount
            {
                Id = 666,
                DiscountPercent = 0.15f, // 15% discount
                StartDate = baseDate,
                EndDate = baseDate.AddDays(1)
            };
            
            product.Discounts = new List<Discount> { discount };
            if (product.BasePrice < 0)
                product.BasePrice = Math.Abs(product.BasePrice);

            // Act & Assert - Test boundary conditions
            var activeOnStartDate = _pricingService.GetActiveDiscount(product, baseDate);
            var activeOnEndDate = _pricingService.GetActiveDiscount(product, baseDate.AddDays(1));
            var inactiveBeforeStart = _pricingService.GetActiveDiscount(product, baseDate.AddDays(-1));
            var inactiveAfterEnd = _pricingService.GetActiveDiscount(product, baseDate.AddDays(2));

            var boundaryTestsCorrect = 
                activeOnStartDate != null && // Should be active on start date
                activeOnEndDate != null && // Should be active on end date (inclusive)
                inactiveBeforeStart == null && // Should be inactive before start
                inactiveAfterEnd == null; // Should be inactive after end

            return boundaryTestsCorrect
                .ToProperty()
                .Label($"Boundary date tests failed: " +
                       $"OnStart={activeOnStartDate != null}, OnEnd={activeOnEndDate != null}, " +
                       $"BeforeStart={inactiveBeforeStart == null}, AfterEnd={inactiveAfterEnd == null}");
        }
    }

    public static class DiscountValidityGenerators
    {
        public static Arbitrary<Product> Product()
        {
            return Gen.Fresh(() =>
            {
                var product = new Product
                {
                    Id = Gen.Choose(1, 1000).Sample(0, 1).First(),
                    CategoryId = Gen.Choose(1, 100).Sample(0, 1).First(),
                    Name = Gen.Elements("Product A", "Product B", "Product C").Sample(0, 1).First(),
                    Description = "Test Description",
                    Content = "Test Content",
                    BasePrice = Gen.Choose(-100, 1000).Select(x => (decimal)x).Sample(0, 1).First(),
                    ImageUrl = "test.jpg",
                    AverageRating = Gen.Choose(0, 50).Select(x => (decimal)x / 10).Sample(0, 1).First()
                };

                // Generate discounts with various validity scenarios
                var discountCount = Gen.Choose(0, 4).Sample(0, 1).First();
                var discounts = new List<Discount>();
                
                for (int i = 0; i < discountCount; i++)
                {
                    var startDaysOffset = Gen.Choose(-90, 90).Sample(0, 1).First();
                    var duration = Gen.Choose(1, 60).Sample(0, 1).First();
                    
                    discounts.Add(new Discount
                    {
                        Id = i + 1,
                        DiscountPercent = Gen.Choose(-20, 100).Select(x => (float)x / 100).Sample(0, 1).First(), // Include invalid percentages
                        StartDate = DateTime.UtcNow.AddDays(startDaysOffset),
                        EndDate = DateTime.UtcNow.AddDays(startDaysOffset + duration)
                    });
                }
                
                product.Discounts = discounts;
                return product;
            }).ToArbitrary();
        }

        public static Arbitrary<DateTime> TestDateTime()
        {
            return Gen.Choose(-180, 180) // 6 months range
                .Select(days => DateTime.UtcNow.AddDays(days))
                .ToArbitrary();
        }
    }
}