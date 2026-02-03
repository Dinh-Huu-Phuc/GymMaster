using FsCheck;
using FsCheck.Xunit;
using GymAPI.Models;
using GymAPI.Services;

namespace GymAPI.Tests.PropertyTests
{
    public class PricingPropertyTests
    {
        private readonly PricingService _pricingService;

        public PricingPropertyTests()
        {
            _pricingService = new PricingService();
        }

        [Property(Arbitrary = new[] { typeof(PricingGenerators) })]
        public Property DynamicPricingCalculation_ShouldCalculateCorrectFinalPrice(Product product, DateTime currentDate)
        {
            // Feature: ecommerce-store, Property 8: Dynamic Pricing Calculation
            // **Validates: Requirements 4.1, 4.2**
            
            // Arrange - Ensure product has valid base price
            if (product.BasePrice < 0)
                product.BasePrice = Math.Abs(product.BasePrice);

            // Act
            var finalPrice = _pricingService.CalculateFinalPrice(product, currentDate);
            var activeDiscount = _pricingService.GetActiveDiscount(product, currentDate);

            // Assert
            if (activeDiscount != null)
            {
                // When there's an active discount, final price should be BasePrice * (1 - DiscountPercent)
                var expectedPrice = product.BasePrice * (1 - (decimal)Math.Max(0, Math.Min(1, activeDiscount.DiscountPercent)));
                var priceCalculationCorrect = Math.Abs(finalPrice - Math.Max(0, expectedPrice)) < 0.01m;
                
                return priceCalculationCorrect
                    .ToProperty()
                    .Label($"With discount: Expected={Math.Max(0, expectedPrice)}, Actual={finalPrice}, " +
                           $"BasePrice={product.BasePrice}, DiscountPercent={activeDiscount.DiscountPercent}");
            }
            else
            {
                // When there's no active discount, final price should equal base price
                var priceEqualsBase = finalPrice == product.BasePrice;
                
                return priceEqualsBase
                    .ToProperty()
                    .Label($"Without discount: Expected={product.BasePrice}, Actual={finalPrice}");
            }
        }

        [Property(Arbitrary = new[] { typeof(PricingGenerators) })]
        public Property DynamicPricingCalculation_ShouldNeverReturnNegativePrice(Product product, DateTime currentDate)
        {
            // Feature: ecommerce-store, Property 8: Dynamic Pricing Calculation
            // **Validates: Requirements 4.1, 4.2**
            
            // Arrange - Test both valid and invalid base prices
            if (product.BasePrice < 0)
            {
                // Should throw exception for negative base price
                var throwsException = false;
                try
                {
                    _pricingService.CalculateFinalPrice(product, currentDate);
                }
                catch (ArgumentException)
                {
                    throwsException = true;
                }
                
                return throwsException
                    .ToProperty()
                    .Label($"Should throw exception for negative BasePrice: {product.BasePrice}");
            }
            else
            {
                // Act - For valid base prices
                var finalPrice = _pricingService.CalculateFinalPrice(product, currentDate);

                // Assert - Final price should never be negative
                var priceIsNonNegative = finalPrice >= 0;
                
                return priceIsNonNegative
                    .ToProperty()
                    .Label($"Price should be non-negative: FinalPrice={finalPrice}, BasePrice={product.BasePrice}");
            }
        }

        [Property(Arbitrary = new[] { typeof(PricingGenerators) })]
        public Property DynamicPricingCalculation_ShouldHandleExtremeDiscounts(Product product, DateTime currentDate)
        {
            // Feature: ecommerce-store, Property 8: Dynamic Pricing Calculation
            // **Validates: Requirements 4.1, 4.2**
            
            // Arrange - Only test with valid base prices
            if (product.BasePrice < 0)
            {
                product.BasePrice = Math.Abs(product.BasePrice);
            }
            
            // Create extreme discount scenarios
            if (product.Discounts.Any())
            {
                var discount = product.Discounts.First();
                // Test with discount > 100% (should be clamped to 100%)
                discount.DiscountPercent = 1.5f; // 150% discount
                discount.StartDate = currentDate.AddDays(-1);
                discount.EndDate = currentDate.AddDays(1);
            }

            // Act
            var finalPrice = _pricingService.CalculateFinalPrice(product, currentDate);

            // Assert - Price should be 0 when discount >= 100%
            var priceHandledCorrectly = finalPrice >= 0 && finalPrice <= product.BasePrice;
            
            return priceHandledCorrectly
                .ToProperty()
                .Label($"Extreme discount handling: FinalPrice={finalPrice}, BasePrice={product.BasePrice}");
        }

        [Property(Arbitrary = new[] { typeof(PricingGenerators) })]
        public Property DynamicPricingCalculation_ShouldBeConsistent(Product product, DateTime currentDate)
        {
            // Feature: ecommerce-store, Property 8: Dynamic Pricing Calculation
            // **Validates: Requirements 4.1, 4.2**
            
            // Arrange - Only test with valid base prices
            if (product.BasePrice < 0)
            {
                product.BasePrice = Math.Abs(product.BasePrice);
            }
            
            // Act - Calculate price multiple times
            var price1 = _pricingService.CalculateFinalPrice(product, currentDate);
            var price2 = _pricingService.CalculateFinalPrice(product, currentDate);
            var price3 = _pricingService.CalculateFinalPrice(product, currentDate);

            // Assert - Should return same result for same inputs
            var pricesAreConsistent = price1 == price2 && price2 == price3;
            
            return pricesAreConsistent
                .ToProperty()
                .Label($"Pricing consistency: Price1={price1}, Price2={price2}, Price3={price3}");
        }

        [Property(Arbitrary = new[] { typeof(PricingGenerators) })]
        public Property DynamicPricingCalculation_ShouldHandleNullInputs()
        {
            // Feature: ecommerce-store, Property 8: Dynamic Pricing Calculation
            // **Validates: Requirements 4.1, 4.2**
            
            // Act & Assert - Should throw ArgumentNullException for null product
            var throwsForNullProduct = false;
            try
            {
                _pricingService.CalculateFinalPrice(null!, DateTime.UtcNow);
            }
            catch (ArgumentNullException)
            {
                throwsForNullProduct = true;
            }
            
            return throwsForNullProduct
                .ToProperty()
                .Label("Should throw ArgumentNullException for null product");
        }
    }

    public static class PricingGenerators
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

                // Generate discounts with various scenarios
                var discountCount = Gen.Choose(0, 3).Sample(0, 1).First();
                var discounts = new List<Discount>();
                
                for (int i = 0; i < discountCount; i++)
                {
                    var startDaysOffset = Gen.Choose(-60, 60).Sample(0, 1).First();
                    var endDaysOffset = Gen.Choose(startDaysOffset + 1, startDaysOffset + 90).Sample(0, 1).First();
                    
                    discounts.Add(new Discount
                    {
                        Id = i + 1,
                        DiscountPercent = Gen.Choose(-10, 150).Select(x => (float)x / 100).Sample(0, 1).First(), // Allow negative and >100% for edge cases
                        StartDate = DateTime.UtcNow.AddDays(startDaysOffset),
                        EndDate = DateTime.UtcNow.AddDays(endDaysOffset)
                    });
                }
                
                product.Discounts = discounts;
                return product;
            }).ToArbitrary();
        }

        public static Arbitrary<DateTime> TestDateTime()
        {
            return Gen.Choose(-365, 365) // 1 year range
                .Select(days => System.DateTime.UtcNow.AddDays(days))
                .ToArbitrary();
        }
    }
}