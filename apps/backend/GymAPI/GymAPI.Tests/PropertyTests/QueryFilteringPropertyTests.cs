using FsCheck;
using FsCheck.Xunit;
using GymAPI.DTOs;
using GymAPI.Models;
using GymAPI.Services;
using Microsoft.EntityFrameworkCore;
using GymAPI.Data;

namespace GymAPI.Tests.PropertyTests
{
    public class QueryFilteringPropertyTests : IDisposable
    {
        private readonly GymDbContext _context;
        private readonly FilterService _filterService;

        public QueryFilteringPropertyTests()
        {
            // Setup in-memory database
            var options = new DbContextOptionsBuilder<GymDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;
            
            _context = new GymDbContext(options);
            _filterService = new FilterService();
            
            // Seed test data
            SeedTestData().Wait();
        }

        [Property(Arbitrary = new[] { typeof(FilteringGenerators) })]
        public Property QueryFilteringCorrectness_CategoryFilterShouldReturnOnlyMatchingProducts(int? categoryId)
        {
            // Feature: ecommerce-store, Property 4: Query Filtering Correctness
            // **Validates: Requirements 2.3, 6.1, 6.2, 6.3, 6.4, 6.5**
            
            // Arrange
            var parameters = new ProductQueryParameters { CategoryId = categoryId };
            var query = _context.Products.AsQueryable();

            // Act
            var filteredQuery = _filterService.ApplyFilters(query, parameters);
            var results = filteredQuery.ToList();

            // Assert
            if (categoryId.HasValue)
            {
                // All returned products should belong to the specified category
                var allMatchCategory = results.All(p => p.CategoryId == categoryId.Value);
                
                // Should not return products from other categories
                var otherCategoryProducts = _context.Products.Where(p => p.CategoryId != categoryId.Value).ToList();
                var noOtherCategoryProducts = !results.Any(r => otherCategoryProducts.Any(o => o.Id == r.Id));
                
                return (allMatchCategory && noOtherCategoryProducts)
                    .ToProperty()
                    .Label($"Category filter failed: CategoryId={categoryId}, " +
                           $"ResultCount={results.Count}, AllMatchCategory={allMatchCategory}, " +
                           $"NoOtherCategoryProducts={noOtherCategoryProducts}");
            }
            else
            {
                // When no category filter, should return all products
                var totalProducts = _context.Products.Count();
                var returnsAllProducts = results.Count == totalProducts;
                
                return returnsAllProducts
                    .ToProperty()
                    .Label($"No category filter should return all products: " +
                           $"Expected={totalProducts}, Actual={results.Count}");
            }
        }

        [Property(Arbitrary = new[] { typeof(FilteringGenerators) })]
        public Property QueryFilteringCorrectness_DiscountFilterShouldReturnCorrectProducts(bool? hasDiscount)
        {
            // Feature: ecommerce-store, Property 4: Query Filtering Correctness
            // **Validates: Requirements 2.3, 6.1, 6.2, 6.3, 6.4, 6.5**
            
            // Arrange
            var currentDate = DateTime.UtcNow;
            var parameters = new ProductQueryParameters { HasDiscount = hasDiscount };
            var query = _context.Products.Include(p => p.Discounts).AsQueryable();

            // Act
            var filteredQuery = _filterService.ApplyFilters(query, parameters);
            var results = filteredQuery.ToList();

            // Assert
            if (hasDiscount.HasValue)
            {
                if (hasDiscount.Value)
                {
                    // All returned products should have active discounts
                    var allHaveActiveDiscounts = results.All(p => 
                        p.Discounts.Any(d => currentDate >= d.StartDate && currentDate <= d.EndDate));
                    
                    return allHaveActiveDiscounts
                        .ToProperty()
                        .Label($"HasDiscount=true filter failed: ResultCount={results.Count}, " +
                               $"AllHaveActiveDiscounts={allHaveActiveDiscounts}");
                }
                else
                {
                    // All returned products should NOT have active discounts
                    var noneHaveActiveDiscounts = results.All(p => 
                        !p.Discounts.Any(d => currentDate >= d.StartDate && currentDate <= d.EndDate));
                    
                    return noneHaveActiveDiscounts
                        .ToProperty()
                        .Label($"HasDiscount=false filter failed: ResultCount={results.Count}, " +
                               $"NoneHaveActiveDiscounts={noneHaveActiveDiscounts}");
                }
            }
            else
            {
                // When no discount filter, should return all products
                var totalProducts = _context.Products.Count();
                var returnsAllProducts = results.Count == totalProducts;
                
                return returnsAllProducts
                    .ToProperty()
                    .Label($"No discount filter should return all products: " +
                           $"Expected={totalProducts}, Actual={results.Count}");
            }
        }

        [Property(Arbitrary = new[] { typeof(FilteringGenerators) })]
        public Property QueryFilteringCorrectness_CombinedFiltersShouldApplySimultaneously(int? categoryId, bool? hasDiscount)
        {
            // Feature: ecommerce-store, Property 4: Query Filtering Correctness
            // **Validates: Requirements 2.3, 6.1, 6.2, 6.3, 6.4, 6.5**
            
            // Arrange
            var currentDate = DateTime.UtcNow;
            var parameters = new ProductQueryParameters 
            { 
                CategoryId = categoryId, 
                HasDiscount = hasDiscount 
            };
            var query = _context.Products.Include(p => p.Discounts).AsQueryable();

            // Act
            var filteredQuery = _filterService.ApplyFilters(query, parameters);
            var results = filteredQuery.ToList();

            // Assert - All results should match ALL specified filters
            var allMatchFilters = true;
            var failureReasons = new List<string>();

            foreach (var product in results)
            {
                // Check category filter
                if (categoryId.HasValue && product.CategoryId != categoryId.Value)
                {
                    allMatchFilters = false;
                    failureReasons.Add($"Product {product.Id} has CategoryId {product.CategoryId}, expected {categoryId.Value}");
                }

                // Check discount filter
                if (hasDiscount.HasValue)
                {
                    var hasActiveDiscount = product.Discounts.Any(d => 
                        currentDate >= d.StartDate && currentDate <= d.EndDate);
                    
                    if (hasDiscount.Value && !hasActiveDiscount)
                    {
                        allMatchFilters = false;
                        failureReasons.Add($"Product {product.Id} should have active discount but doesn't");
                    }
                    else if (!hasDiscount.Value && hasActiveDiscount)
                    {
                        allMatchFilters = false;
                        failureReasons.Add($"Product {product.Id} should not have active discount but does");
                    }
                }
            }

            return allMatchFilters
                .ToProperty()
                .Label($"Combined filters failed: CategoryId={categoryId}, HasDiscount={hasDiscount}, " +
                       $"ResultCount={results.Count}, Failures=[{string.Join(", ", failureReasons)}]");
        }

        [Property(Arbitrary = new[] { typeof(FilteringGenerators) })]
        public Property QueryFilteringCorrectness_FiltersShouldNotModifyOriginalQuery()
        {
            // Feature: ecommerce-store, Property 4: Query Filtering Correctness
            // **Validates: Requirements 2.3, 6.1, 6.2, 6.3, 6.4, 6.5**
            
            // Arrange
            var parameters = new ProductQueryParameters { CategoryId = 1, HasDiscount = true };
            var originalQuery = _context.Products.AsQueryable();
            var originalCount = originalQuery.Count();

            // Act
            var filteredQuery = _filterService.ApplyFilters(originalQuery, parameters);
            var filteredCount = filteredQuery.Count();
            var originalCountAfterFilter = originalQuery.Count();

            // Assert - Original query should remain unchanged
            var originalQueryUnchanged = originalCount == originalCountAfterFilter;
            
            return originalQueryUnchanged
                .ToProperty()
                .Label($"Filter should not modify original query: " +
                       $"OriginalCount={originalCount}, AfterFilterCount={originalCountAfterFilter}, " +
                       $"FilteredCount={filteredCount}");
        }

        [Property(Arbitrary = new[] { typeof(FilteringGenerators) })]
        public Property QueryFilteringCorrectness_EmptyFiltersShouldReturnAllProducts()
        {
            // Feature: ecommerce-store, Property 4: Query Filtering Correctness
            // **Validates: Requirements 2.3, 6.1, 6.2, 6.3, 6.4, 6.5**
            
            // Arrange
            var parameters = new ProductQueryParameters(); // No filters
            var query = _context.Products.AsQueryable();
            var totalProducts = query.Count();

            // Act
            var filteredQuery = _filterService.ApplyFilters(query, parameters);
            var results = filteredQuery.ToList();

            // Assert - Should return all products when no filters applied
            var returnsAllProducts = results.Count == totalProducts;
            
            return returnsAllProducts
                .ToProperty()
                .Label($"Empty filters should return all products: " +
                       $"Expected={totalProducts}, Actual={results.Count}");
        }

        private async Task SeedTestData()
        {
            // Clear existing data
            _context.Products.RemoveRange(_context.Products);
            _context.Categories.RemoveRange(_context.Categories);
            _context.Discounts.RemoveRange(_context.Discounts);
            await _context.SaveChangesAsync();

            // Add test categories
            var categories = new List<Category>
            {
                new Category { Id = 1, Name = "Electronics", Slug = "electronics", IsActive = true },
                new Category { Id = 2, Name = "Clothing", Slug = "clothing", IsActive = true },
                new Category { Id = 3, Name = "Books", Slug = "books", IsActive = true }
            };
            _context.Categories.AddRange(categories);

            // Add test discounts
            var activeDiscount = new Discount 
            { 
                Id = 1, 
                DiscountPercent = 0.2f, 
                StartDate = DateTime.UtcNow.AddDays(-5), 
                EndDate = DateTime.UtcNow.AddDays(5) 
            };
            var expiredDiscount = new Discount 
            { 
                Id = 2, 
                DiscountPercent = 0.15f, 
                StartDate = DateTime.UtcNow.AddDays(-20), 
                EndDate = DateTime.UtcNow.AddDays(-10) 
            };
            var futureDiscount = new Discount 
            { 
                Id = 3, 
                DiscountPercent = 0.25f, 
                StartDate = DateTime.UtcNow.AddDays(10), 
                EndDate = DateTime.UtcNow.AddDays(20) 
            };
            
            _context.Discounts.AddRange(activeDiscount, expiredDiscount, futureDiscount);

            // Add test products with various discount scenarios
            var products = new List<Product>
            {
                // Electronics with active discount
                new Product { Id = 1, CategoryId = 1, Name = "Laptop", BasePrice = 1000, AverageRating = 4.5m, Discounts = new List<Discount> { activeDiscount } },
                // Electronics without discount
                new Product { Id = 2, CategoryId = 1, Name = "Phone", BasePrice = 800, AverageRating = 4.2m, Discounts = new List<Discount>() },
                // Clothing with expired discount (no active discount)
                new Product { Id = 3, CategoryId = 2, Name = "Shirt", BasePrice = 50, AverageRating = 4.0m, Discounts = new List<Discount> { expiredDiscount } },
                // Clothing with future discount (no active discount)
                new Product { Id = 4, CategoryId = 2, Name = "Pants", BasePrice = 80, AverageRating = 4.3m, Discounts = new List<Discount> { futureDiscount } },
                // Books with active discount
                new Product { Id = 5, CategoryId = 3, Name = "Novel", BasePrice = 20, AverageRating = 4.8m, Discounts = new List<Discount> { activeDiscount } },
                // Books without discount
                new Product { Id = 6, CategoryId = 3, Name = "Textbook", BasePrice = 100, AverageRating = 4.1m, Discounts = new List<Discount>() }
            };
            _context.Products.AddRange(products);

            await _context.SaveChangesAsync();
        }

        public void Dispose()
        {
            _context.Dispose();
        }
    }

    public static class FilteringGenerators
    {
        public static Arbitrary<int?> CategoryId()
        {
            return Gen.Elements<int?>(null, 1, 2, 3, 4, 5).ToArbitrary();
        }

        public static Arbitrary<bool?> HasDiscount()
        {
            return Gen.Elements<bool?>(null, true, false).ToArbitrary();
        }
    }
}