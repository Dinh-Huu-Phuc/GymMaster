using FsCheck;
using FsCheck.Xunit;
using GymAPI.Models;
using GymAPI.Services;

namespace GymAPI.Tests.PropertyTests
{
    public class SaleStatusPropertyTests
    {
        private readonly PricingService _pricingService;

        public SaleStatusPropertyTests()
        {
            _pricingService = new PricingService();
        }

        [Property(Arbitrary = new[] { typeof(SaleStatusGenerators) })]
        public Property SaleStatusDetermination_ShouldBeConsistentWithActiveDiscount(Product product, DateTime currentDate)
        {
            // Feature: ecommerce-store, Property 10: Sale Status Determination
            // **Validates: Requirements 4.4, 4.5**
            
            // Arrange - Ensure valid base price
            if (product.BasePrice < 0)
                product.BasePrice = Math.Abs(product.BasePrice);

            // Act
            var isOnSale = _pricingService.IsOnSale(product, currentDate);
            var activeDiscount = _pricingService.GetActiveDiscount(product, currentDate);

            // Assert - IsOnSale should be true if and only if there's an active discount
            var isConsistent = (isOnSale && activeDiscount != null) || (!isOnSale && activeDiscount == null);
            
            return isConsistent
                .ToProperty()
                .Label($"Sale status inconsistent with active discount: " +
                       $"IsOnSale={isOnSale}, HasActiveDiscount={activeDiscount != null}");
        }

        [Property(Arbitrary = new[] { typeof(SaleStatusGenerators) })]
        public Property SaleStatusDetermination_ShouldReturnFalseForNullProduct()
        {
            // Feature: ecommerce-store, Property 10: Sale Status Determination
            // **Validates: Requirements 4.4, 4.5**
            
            // Act
            var isOnSale = _pricingService.IsOnSale(null!, DateTime.UtcNow);

            // Assert - Should return false for null product
            return (!isOnSale)
                .ToProperty()
                .Label("Should return false for null product");
        }

        [Property(Arbitrary = new[] { typeof(SaleStatusGenerators) })]
        public Property SaleStatusDetermination_ShouldReturnFalseForProductWithoutDiscounts(Product product, DateTime currentDate)
        {
            // Feature: ecommerce-store, Property 10: Sale Status Determination
            // **Validates: Requirements 4.4, 4.5**
            
            // Arrange - Remove all discounts
            product.Discounts = new List<Discount>();
            if (product.BasePrice < 0)
                product.BasePrice = Math.Abs(product.BasePrice);

            // Act
            var isOnSale = _pricingService.IsOnSale(product, currentDate);

            // Assert - Should return false when no discounts exist
            return (!isOnSale)
                .ToProperty()
                .Label("Should return false for product without discounts");
        }

        [Property(Arbitrary = new[] { typeof(SaleStatusGenerators) })]
        public Property SaleStatusDetermination_ShouldReturnFalseForExpiredDiscounts(Product product, DateTime currentDate)
        {
            // Feature: ecommerce-store, Property 10: Sale Status Determination
            // **Validates: Requirements 4.4, 4.5**
            
            // Arrange - Set all discounts to be expired
            var expiredDiscounts = new List<Discount>();
            for (int i = 0; i < 3; i++)
            {
                expiredDiscounts.Add(new Discount
                {
                    Id = i + 1,
                    DiscountPercent = 0.1f + (i * 0.05f), // 10%, 15%, 20%
                    StartDate = currentDate.AddDays(-30 - i),
                    EndDate = currentDate.AddDays(-1 - i) // All expired
                });
            }
            
            product.Discounts = expiredDiscounts;
            if (product.BasePrice < 0)
                product.BasePrice = Math.Abs(product.BasePrice);

            // Act
            var isOnSale = _pricingService.IsOnSale(product, currentDate);

            // Assert - Should return false when all discounts are expired
            return (!isOnSale)
                .ToProperty()
                .Label("Should return false for product with only expired discounts");
        }

        [Property(Arbitrary = new[] { typeof(SaleStatusGenerators) })]
        public Property SaleStatusDetermination_ShouldReturnTrueForActiveDiscount(Product product, DateTime currentDate)
        {
            // Feature: ecommerce-store, Property 10: Sale Status Determination
            // **Validates: Requirements 4.4, 4.5**
            
            // Arrange - Add an active discount
            var activeDiscount = new Discount
            {
                Id = 999,
                DiscountPercent = 0.25f, // 25% discount
                StartDate = currentDate.AddDays(-1),
                EndDate = currentDate.AddDays(1) // Active now
            };
            
            product.Discounts = new List<Discount> { activeDiscount };
            if (product.BasePrice < 0)
                product.BasePrice = Math.Abs(product.BasePrice);

            // Act
            var isOnSale = _pricingService.IsOnSale(product, currentDate);

            // Assert - Should return true when there's an active discount
            return isOnSale
                .ToProperty()
                .Label("Should return true for product with active discount");
        }

        [Property(Arbitrary = new[] { typeof(SaleStatusGenerators) })]
        public Property SaleStatusDetermination_ShouldIgnoreInvalidDiscounts(Product product, DateTime currentDate)
        {
            // Feature: ecommerce-store, Property 10: Sale Status Determination
            // **Validates: Requirements 4.4, 4.5**
            
            // Arrange - Add invalid discounts (zero or negative percentage)
            var invalidDiscounts = new List<Discount>
            {
                new Discount
                {
                    Id = 1,
                    DiscountPercent = 0f, // Zero discount
                    StartDate = currentDate.AddDays(-1),
                    EndDate = currentDate.AddDays(1)
                },
                new Discount
                {
                    Id = 2,
                    DiscountPercent = -0.1f, // Negative discount
                    StartDate = currentDate.AddDays(-1),
                    EndDate = currentDate.AddDays(1)
                }
            };
            
            product.Discounts = invalidDiscounts;
            if (product.BasePrice < 0)
                product.BasePrice = Math.Abs(product.BasePrice);

            // Act
            var isOnSale = _pricingService.IsOnSale(product, currentDate);

            // Assert - Should return false when only invalid discounts exist
            return (!isOnSale)
                .ToProperty()
                .Label("Should return false for product with only invalid discounts");
        }

        [Property(Arbitrary = new[] { typeof(SaleStatusGenerators) })]
        public Property SaleStatusDetermination_ShouldHandleMixedDiscounts(Product product, DateTime currentDate)
        {
            // Feature: ecommerce-store, Property 10: Sale Status Determination
            // **Validates: Requirements 4.4, 4.5**
            
            // Arrange - Mix of valid, invalid, expired, and future discounts
            var mixedDiscounts = new List<Discount>
            {
                new Discount // Expired
                {
                    Id = 1,
                    DiscountPercent = 0.2f,
                    StartDate = currentDate.AddDays(-30),
                    EndDate = currentDate.AddDays(-1)
                },
                new Discount // Future
                {
                    Id = 2,
                    DiscountPercent = 0.15f,
                    StartDate = currentDate.AddDays(1),
                    EndDate = currentDate.AddDays(30)
                },
                new Discount // Invalid percentage
                {
                    Id = 3,
                    DiscountPercent = 0f,
                    StartDate = currentDate.AddDays(-1),
                    EndDate = currentDate.AddDays(1)
                },
                new Discount // Valid and active
                {
                    Id = 4,
                    DiscountPercent = 0.1f,
                    StartDate = currentDate.AddDays(-1),
                    EndDate = currentDate.AddDays(1)
                }
            };
            
            product.Discounts = mixedDiscounts;
            if (product.BasePrice < 0)
                product.BasePrice = Math.Abs(product.BasePrice);

            // Act
            var isOnSale = _pricingService.IsOnSale(product, currentDate);

            // Assert - Should return true because there's one valid active discount
            return isOnSale
                .ToProperty()
                .Label("Should return true when at least one valid active discount exists among mixed discounts");
        }

        [Property(Arbitrary = new[] { typeof(SaleStatusGenerators) })]
        public Property SaleStatusDetermination_ShouldBeConsistentAcrossMultipleCalls(Product product, DateTime currentDate)
        {
            // Feature: ecommerce-store, Property 10: Sale Status Determination
            // **Validates: Requirements 4.4, 4.5**
            
            // Arrange
            if (product.BasePrice < 0)
                product.BasePrice = Math.Abs(product.BasePrice);

            // Act - Call multiple times
            var result1 = _pricingService.IsOnSale(product, currentDate);
            var result2 = _pricingService.IsOnSale(product, currentDate);
            var result3 = _pricingService.IsOnSale(product, currentDate);

            // Assert - Should return consistent results
            var isConsistent = result1 == result2 && result2 == result3;
            
            return isConsistent
                .ToProperty()
                .Label($"Sale status should be consistent across calls: {result1}, {result2}, {result3}");
        }
    }

    public static class SaleStatusGenerators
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

                // Generate discounts with various scenarios for sale status testing
                var discountCount = Gen.Choose(0, 5).Sample(0, 1).First();
                var discounts = new List<Discount>();
                
                for (int i = 0; i < discountCount; i++)
                {
                    var scenario = Gen.Choose(1, 4).Sample(0, 1).First();
                    var baseDate = DateTime.UtcNow;
                    
                    switch (scenario)
                    {
                        case 1: // Active discount
                            discounts.Add(new Discount
                            {
                                Id = i + 1,
                                DiscountPercent = Gen.Choose(1, 50).Select(x => (float)x / 100).Sample(0, 1).First(),
                                StartDate = baseDate.AddDays(-Gen.Choose(1, 30).Sample(0, 1).First()),
                                EndDate = baseDate.AddDays(Gen.Choose(1, 30).Sample(0, 1).First())
                            });
                            break;
                        case 2: // Expired discount
                            discounts.Add(new Discount
                            {
                                Id = i + 1,
                                DiscountPercent = Gen.Choose(1, 50).Select(x => (float)x / 100).Sample(0, 1).First(),
                                StartDate = baseDate.AddDays(-Gen.Choose(30, 60).Sample(0, 1).First()),
                                EndDate = baseDate.AddDays(-Gen.Choose(1, 29).Sample(0, 1).First())
                            });
                            break;
                        case 3: // Future discount
                            discounts.Add(new Discount
                            {
                                Id = i + 1,
                                DiscountPercent = Gen.Choose(1, 50).Select(x => (float)x / 100).Sample(0, 1).First(),
                                StartDate = baseDate.AddDays(Gen.Choose(1, 30).Sample(0, 1).First()),
                                EndDate = baseDate.AddDays(Gen.Choose(31, 60).Sample(0, 1).First())
                            });
                            break;
                        case 4: // Invalid discount (zero or negative percentage)
                            discounts.Add(new Discount
                            {
                                Id = i + 1,
                                DiscountPercent = Gen.Choose(-20, 0).Select(x => (float)x / 100).Sample(0, 1).First(),
                                StartDate = baseDate.AddDays(-Gen.Choose(1, 30).Sample(0, 1).First()),
                                EndDate = baseDate.AddDays(Gen.Choose(1, 30).Sample(0, 1).First())
                            });
                            break;
                    }
                }
                
                product.Discounts = discounts;
                return product;
            }).ToArbitrary();
        }

        public static Arbitrary<DateTime> TestDateTime()
        {
            return Gen.Choose(-90, 90) // 3 months range
                .Select(days => DateTime.UtcNow.AddDays(days))
                .ToArbitrary();
        }
    }
}