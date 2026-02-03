using FsCheck;
using FsCheck.Xunit;
using GymAPI.DTOs;
using GymAPI.Models;
using GymAPI.Repositories;
using GymAPI.Services;
using Microsoft.EntityFrameworkCore;
using GymAPI.Data;
using Moq;

namespace GymAPI.Tests.PropertyTests
{
    public class PaginationPropertyTests : IDisposable
    {
        private readonly GymDbContext _context;
        private readonly IProductRepository _repository;
        private readonly Mock<IFilterService> _mockFilterService;
        private readonly Mock<ISortService> _mockSortService;

        public PaginationPropertyTests()
        {
            // Setup in-memory database
            var options = new DbContextOptionsBuilder<GymDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;
            
            _context = new GymDbContext(options);
            
            // Setup mocks
            _mockFilterService = new Mock<IFilterService>();
            _mockSortService = new Mock<ISortService>();
            
            // Setup default mock behavior - return query as-is
            _mockFilterService.Setup(x => x.ApplyFilters(It.IsAny<IQueryable<Product>>(), It.IsAny<ProductQueryParameters>()))
                .Returns<IQueryable<Product>, ProductQueryParameters>((query, _) => query);
            
            _mockSortService.Setup(x => x.ApplySorting(It.IsAny<IQueryable<Product>>(), It.IsAny<string>()))
                .Returns<IQueryable<Product>, string>((query, _) => query.OrderBy(p => p.Id));
            
            _repository = new ProductRepository(_context, _mockFilterService.Object, _mockSortService.Object);
            
            // Seed test data
            SeedTestData().Wait();
        }

        [Property(Arbitrary = new[] { typeof(PaginationGenerators) })]
        public Property PaginationBehaviorConsistency_ShouldReturnCorrectPageSubset(int pageIndex, int pageSize)
        {
            // Feature: ecommerce-store, Property 5: Pagination Behavior Consistency
            // **Validates: Requirements 2.4, 8.1, 8.2, 8.4, 8.5**
            
            // Arrange - Ensure valid parameters
            pageIndex = Math.Max(1, Math.Min(pageIndex, 10)); // Clamp to valid range
            pageSize = Math.Max(1, Math.Min(pageSize, 50)); // Clamp to valid range
            
            var parameters = new ProductQueryParameters 
            { 
                PageIndex = pageIndex, 
                PageSize = pageSize 
            };

            // Act
            var result = _repository.GetProductsAsync(parameters).Result;
            var totalProducts = _context.Products.Count();

            // Assert - Check pagination metadata
            var expectedTotalPages = (int)Math.Ceiling((double)totalProducts / pageSize);
            var expectedHasPrevious = pageIndex > 1;
            var expectedHasNext = pageIndex < expectedTotalPages;
            var expectedItemCount = Math.Min(pageSize, Math.Max(0, totalProducts - (pageIndex - 1) * pageSize));

            var metadataCorrect = 
                result.TotalCount == totalProducts &&
                result.PageIndex == pageIndex &&
                result.PageSize == pageSize &&
                result.TotalPages == expectedTotalPages &&
                result.HasPreviousPage == expectedHasPrevious &&
                result.HasNextPage == expectedHasNext &&
                result.Items.Count() == expectedItemCount;

            return metadataCorrect
                .ToProperty()
                .Label($"Pagination metadata incorrect: PageIndex={pageIndex}, PageSize={pageSize}, " +
                       $"TotalProducts={totalProducts}, ExpectedPages={expectedTotalPages}, " +
                       $"ActualPages={result.TotalPages}, ExpectedItems={expectedItemCount}, " +
                       $"ActualItems={result.Items.Count()}, HasPrev={result.HasPreviousPage}({expectedHasPrevious}), " +
                       $"HasNext={result.HasNextPage}({expectedHasNext})");
        }

        [Property(Arbitrary = new[] { typeof(PaginationGenerators) })]
        public Property PaginationBehaviorConsistency_ShouldReturnUniqueItemsAcrossPages(int pageSize)
        {
            // Feature: ecommerce-store, Property 5: Pagination Behavior Consistency
            // **Validates: Requirements 2.4, 8.1, 8.2, 8.4, 8.5**
            
            // Arrange - Ensure valid page size
            pageSize = Math.Max(1, Math.Min(pageSize, 20)); // Smaller page size for this test
            
            var totalProducts = _context.Products.Count();
            var totalPages = (int)Math.Ceiling((double)totalProducts / pageSize);
            
            if (totalPages <= 1) return true.ToProperty(); // Skip if only one page

            // Act - Get first two pages
            var page1Result = _repository.GetProductsAsync(new ProductQueryParameters 
            { 
                PageIndex = 1, 
                PageSize = pageSize 
            }).Result;
            
            var page2Result = _repository.GetProductsAsync(new ProductQueryParameters 
            { 
                PageIndex = 2, 
                PageSize = pageSize 
            }).Result;

            // Assert - Items should not overlap between pages
            var page1Ids = page1Result.Items.Select(p => p.Id).ToHashSet();
            var page2Ids = page2Result.Items.Select(p => p.Id).ToHashSet();
            var hasOverlap = page1Ids.Intersect(page2Ids).Any();

            return (!hasOverlap)
                .ToProperty()
                .Label($"Pages should not have overlapping items: PageSize={pageSize}, " +
                       $"Page1Count={page1Result.Items.Count()}, Page2Count={page2Result.Items.Count()}, " +
                       $"Overlap={hasOverlap}");
        }

        [Property(Arbitrary = new[] { typeof(PaginationGenerators) })]
        public Property PaginationBehaviorConsistency_ShouldHandleEmptyResults()
        {
            // Feature: ecommerce-store, Property 5: Pagination Behavior Consistency
            // **Validates: Requirements 2.4, 8.1, 8.2, 8.4, 8.5**
            
            // Arrange - Setup filter that returns no results
            _mockFilterService.Setup(x => x.ApplyFilters(It.IsAny<IQueryable<Product>>(), It.IsAny<ProductQueryParameters>()))
                .Returns(_context.Products.Where(p => p.Id == -1)); // Non-existent ID
            
            var parameters = new ProductQueryParameters 
            { 
                PageIndex = 1, 
                PageSize = 10 
            };

            // Act
            var result = _repository.GetProductsAsync(parameters).Result;

            // Assert - Should handle empty results gracefully
            var handlesEmptyCorrectly = 
                result.TotalCount == 0 &&
                result.Items.Count() == 0 &&
                result.TotalPages == 0 &&
                result.HasPreviousPage == false &&
                result.HasNextPage == false &&
                result.PageIndex == 1 &&
                result.PageSize == 10;

            return handlesEmptyCorrectly
                .ToProperty()
                .Label($"Empty results not handled correctly: TotalCount={result.TotalCount}, " +
                       $"ItemCount={result.Items.Count()}, TotalPages={result.TotalPages}");
        }

        [Property(Arbitrary = new[] { typeof(PaginationGenerators) })]
        public Property PaginationBehaviorConsistency_ShouldHandleBeyondLastPage(int pageIndex, int pageSize)
        {
            // Feature: ecommerce-store, Property 5: Pagination Behavior Consistency
            // **Validates: Requirements 2.4, 8.1, 8.2, 8.4, 8.5**
            
            // Arrange - Ensure valid page size and calculate beyond last page
            pageSize = Math.Max(1, Math.Min(pageSize, 10));
            var totalProducts = _context.Products.Count();
            var totalPages = (int)Math.Ceiling((double)totalProducts / pageSize);
            var beyondLastPage = totalPages + Math.Max(1, Math.Abs(pageIndex % 5)); // Page beyond last
            
            var parameters = new ProductQueryParameters 
            { 
                PageIndex = beyondLastPage, 
                PageSize = pageSize 
            };

            // Act
            var result = _repository.GetProductsAsync(parameters).Result;

            // Assert - Should return empty items but correct metadata
            var handlesBeyondLastPageCorrectly = 
                result.TotalCount == totalProducts &&
                result.Items.Count() == 0 &&
                result.TotalPages == totalPages &&
                result.PageIndex == beyondLastPage &&
                result.PageSize == pageSize &&
                result.HasPreviousPage == (beyondLastPage > 1) &&
                result.HasNextPage == false;

            return handlesBeyondLastPageCorrectly
                .ToProperty()
                .Label($"Beyond last page not handled correctly: RequestedPage={beyondLastPage}, " +
                       $"TotalPages={totalPages}, ItemCount={result.Items.Count()}, " +
                       $"TotalCount={result.TotalCount}");
        }

        [Property(Arbitrary = new[] { typeof(PaginationGenerators) })]
        public Property PaginationBehaviorConsistency_ShouldMaintainConsistentOrdering(int pageSize)
        {
            // Feature: ecommerce-store, Property 5: Pagination Behavior Consistency
            // **Validates: Requirements 2.4, 8.1, 8.2, 8.4, 8.5**
            
            // Arrange - Ensure valid page size
            pageSize = Math.Max(1, Math.Min(pageSize, 15));
            
            var totalProducts = _context.Products.Count();
            var totalPages = (int)Math.Ceiling((double)totalProducts / pageSize);
            
            if (totalPages <= 1) return true.ToProperty(); // Skip if only one page

            // Act - Get all pages and collect all items
            var allItemsFromPages = new List<Product>();
            for (int page = 1; page <= totalPages; page++)
            {
                var pageResult = _repository.GetProductsAsync(new ProductQueryParameters 
                { 
                    PageIndex = page, 
                    PageSize = pageSize 
                }).Result;
                
                allItemsFromPages.AddRange(pageResult.Items);
            }

            // Get all items in one query for comparison
            var allItemsDirect = _context.Products.OrderBy(p => p.Id).ToList();

            // Assert - Order should be consistent
            var orderingConsistent = allItemsFromPages.Count == allItemsDirect.Count &&
                allItemsFromPages.Select(p => p.Id).SequenceEqual(allItemsDirect.Select(p => p.Id));

            return orderingConsistent
                .ToProperty()
                .Label($"Ordering not consistent across pages: PageSize={pageSize}, " +
                       $"TotalPages={totalPages}, PaginatedCount={allItemsFromPages.Count}, " +
                       $"DirectCount={allItemsDirect.Count}");
        }

        [Property(Arbitrary = new[] { typeof(PaginationGenerators) })]
        public Property PaginationBehaviorConsistency_ShouldCalculateCorrectTotalPages(int pageSize)
        {
            // Feature: ecommerce-store, Property 5: Pagination Behavior Consistency
            // **Validates: Requirements 2.4, 8.1, 8.2, 8.4, 8.5**
            
            // Arrange - Ensure valid page size
            pageSize = Math.Max(1, Math.Min(pageSize, 50));
            
            var parameters = new ProductQueryParameters 
            { 
                PageIndex = 1, 
                PageSize = pageSize 
            };

            // Act
            var result = _repository.GetProductsAsync(parameters).Result;
            var totalProducts = _context.Products.Count();

            // Assert - Total pages calculation should be correct
            var expectedTotalPages = totalProducts == 0 ? 0 : (int)Math.Ceiling((double)totalProducts / pageSize);
            var totalPagesCorrect = result.TotalPages == expectedTotalPages;

            // Additional validation - last page should not be empty (unless no products)
            if (expectedTotalPages > 0)
            {
                var lastPageResult = _repository.GetProductsAsync(new ProductQueryParameters 
                { 
                    PageIndex = expectedTotalPages, 
                    PageSize = pageSize 
                }).Result;
                
                var lastPageNotEmpty = lastPageResult.Items.Any();
                
                return (totalPagesCorrect && lastPageNotEmpty)
                    .ToProperty()
                    .Label($"Total pages calculation incorrect: PageSize={pageSize}, " +
                           $"TotalProducts={totalProducts}, ExpectedPages={expectedTotalPages}, " +
                           $"ActualPages={result.TotalPages}, LastPageEmpty={!lastPageNotEmpty}");
            }

            return totalPagesCorrect
                .ToProperty()
                .Label($"Total pages calculation incorrect for empty set: " +
                       $"Expected={expectedTotalPages}, Actual={result.TotalPages}");
        }

        private async Task SeedTestData()
        {
            // Clear existing data
            _context.Products.RemoveRange(_context.Products);
            _context.Categories.RemoveRange(_context.Categories);
            await _context.SaveChangesAsync();

            // Add test categories
            var categories = new List<Category>
            {
                new Category { Id = 1, Name = "Electronics", Slug = "electronics", IsActive = true },
                new Category { Id = 2, Name = "Clothing", Slug = "clothing", IsActive = true },
                new Category { Id = 3, Name = "Books", Slug = "books", IsActive = true }
            };
            _context.Categories.AddRange(categories);

            // Add test products (enough for meaningful pagination tests)
            var products = new List<Product>();
            for (int i = 1; i <= 25; i++) // 25 products for good pagination testing
            {
                products.Add(new Product 
                { 
                    Id = i, 
                    CategoryId = ((i - 1) % 3) + 1, // Distribute across categories
                    Name = $"Product {i}", 
                    Description = $"Description {i}",
                    Content = $"Content {i}",
                    BasePrice = 10 + (i * 5), 
                    ImageUrl = $"image{i}.jpg",
                    AverageRating = 3.0m + ((i % 5) * 0.4m) // Ratings from 3.0 to 4.6
                });
            }
            _context.Products.AddRange(products);

            await _context.SaveChangesAsync();
        }

        public void Dispose()
        {
            _context.Dispose();
        }
    }

    public static class PaginationGenerators
    {
        public static Arbitrary<int> PageIndex()
        {
            return Gen.Choose(1, 15).ToArbitrary();
        }

        public static Arbitrary<int> PageSize()
        {
            return Gen.Choose(1, 25).ToArbitrary();
        }
    }
}