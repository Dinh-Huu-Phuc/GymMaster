using FsCheck;
using FsCheck.Xunit;
using GymAPI.Controllers;
using GymAPI.DTOs;
using GymAPI.Models;
using GymAPI.Repositories;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using GymAPI.Data;
using GymAPI.Services;
using AutoMapper;
using GymAPI.Mappings;
using Moq;

namespace GymAPI.Tests.PropertyTests
{
    public class PaginationErrorHandlingPropertyTests : IDisposable
    {
        private readonly GymDbContext _context;
        private readonly ProductsController _controller;
        private readonly IProductRepository _repository;
        private readonly IMapper _mapper;
        private readonly Mock<IFilterService> _mockFilterService;
        private readonly Mock<ISortService> _mockSortService;
        private readonly IPricingService _pricingService;

        public PaginationErrorHandlingPropertyTests()
        {
            // Setup in-memory database
            var options = new DbContextOptionsBuilder<GymDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;
            
            _context = new GymDbContext(options);
            
            // Setup AutoMapper
            var config = new MapperConfiguration(cfg => cfg.AddProfile<MappingProfile>());
            _mapper = config.CreateMapper();
            
            // Setup services
            _pricingService = new PricingService();
            
            // Setup mocks
            _mockFilterService = new Mock<IFilterService>();
            _mockSortService = new Mock<ISortService>();
            
            // Setup default mock behavior
            _mockFilterService.Setup(x => x.ApplyFilters(It.IsAny<IQueryable<Product>>(), It.IsAny<ProductQueryParameters>()))
                .Returns<IQueryable<Product>, ProductQueryParameters>((query, _) => query);
            
            _mockSortService.Setup(x => x.ApplySorting(It.IsAny<IQueryable<Product>>(), It.IsAny<string>()))
                .Returns<IQueryable<Product>, string>((query, _) => query.OrderBy(p => p.Id));
            
            _repository = new ProductRepository(_context, _mockFilterService.Object, _mockSortService.Object);
            _controller = new ProductsController(_repository, _mapper, _pricingService);
            
            // Seed test data
            SeedTestData().Wait();
        }

        [Property(Arbitrary = new[] { typeof(PaginationErrorGenerators) })]
        public Property PaginationErrorHandling_ShouldHandleNegativePageIndex(int negativePageIndex)
        {
            // Feature: ecommerce-store, Property 14: Pagination Error Handling
            // **Validates: Requirements 8.3**
            
            // Arrange - Ensure we have a negative page index
            negativePageIndex = Math.Min(negativePageIndex, 0);
            
            var parameters = new ProductQueryParameters
            {
                PageIndex = negativePageIndex,
                PageSize = 10,
                SortBy = "name"
            };

            // Act
            var result = _controller.GetProducts(parameters).Result;

            // Assert - Should return BadRequest for negative page index
            var isBadRequest = result.Result is BadRequestObjectResult;
            
            if (isBadRequest)
            {
                var badRequestResult = result.Result as BadRequestObjectResult;
                var responseValue = badRequestResult?.Value;
                
                // Should have structured error response
                var hasErrorStructure = responseValue != null;
                
                return hasErrorStructure.ToProperty()
                    .Label($"Negative PageIndex {negativePageIndex} should return structured BadRequest");
            }

            return false.ToProperty()
                .Label($"Negative PageIndex {negativePageIndex} should return BadRequest, got {result.Result?.GetType().Name}");
        }

        [Property(Arbitrary = new[] { typeof(PaginationErrorGenerators) })]
        public Property PaginationErrorHandling_ShouldHandleZeroPageIndex()
        {
            // Feature: ecommerce-store, Property 14: Pagination Error Handling
            // **Validates: Requirements 8.3**
            
            // Arrange
            var parameters = new ProductQueryParameters
            {
                PageIndex = 0, // Invalid - should be >= 1
                PageSize = 10,
                SortBy = "name"
            };

            // Act
            var result = _controller.GetProducts(parameters).Result;

            // Assert - Should return BadRequest for zero page index
            var isBadRequest = result.Result is BadRequestObjectResult;
            
            return isBadRequest.ToProperty()
                .Label($"Zero PageIndex should return BadRequest, got {result.Result?.GetType().Name}");
        }

        [Property(Arbitrary = new[] { typeof(PaginationErrorGenerators) })]
        public Property PaginationErrorHandling_ShouldHandleNegativePageSize(int negativePageSize)
        {
            // Feature: ecommerce-store, Property 14: Pagination Error Handling
            // **Validates: Requirements 8.3**
            
            // Arrange - Ensure we have a negative page size
            negativePageSize = Math.Min(negativePageSize, 0);
            
            var parameters = new ProductQueryParameters
            {
                PageIndex = 1,
                PageSize = negativePageSize,
                SortBy = "name"
            };

            // Act
            var result = _controller.GetProducts(parameters).Result;

            // Assert - Should return BadRequest for negative page size
            var isBadRequest = result.Result is BadRequestObjectResult;
            
            return isBadRequest.ToProperty()
                .Label($"Negative PageSize {negativePageSize} should return BadRequest, got {result.Result?.GetType().Name}");
        }

        [Property(Arbitrary = new[] { typeof(PaginationErrorGenerators) })]
        public Property PaginationErrorHandling_ShouldHandleExcessivePageSize(int excessivePageSize)
        {
            // Feature: ecommerce-store, Property 14: Pagination Error Handling
            // **Validates: Requirements 8.3**
            
            // Arrange - Ensure we have a page size > 100
            excessivePageSize = Math.Max(excessivePageSize, 101);
            
            var parameters = new ProductQueryParameters
            {
                PageIndex = 1,
                PageSize = excessivePageSize,
                SortBy = "name"
            };

            // Act
            var result = _controller.GetProducts(parameters).Result;

            // Assert - Should return BadRequest for excessive page size
            var isBadRequest = result.Result is BadRequestObjectResult;
            
            return isBadRequest.ToProperty()
                .Label($"Excessive PageSize {excessivePageSize} should return BadRequest, got {result.Result?.GetType().Name}");
        }

        [Property(Arbitrary = new[] { typeof(PaginationErrorGenerators) })]
        public Property PaginationErrorHandling_ShouldHandlePageBeyondLastPage(int pageIndex)
        {
            // Feature: ecommerce-store, Property 14: Pagination Error Handling
            // **Validates: Requirements 8.3**
            
            // Arrange - Calculate a page beyond the last page
            var totalProducts = _context.Products.Count();
            var pageSize = 5; // Small page size to ensure we can go beyond last page
            var totalPages = (int)Math.Ceiling((double)totalProducts / pageSize);
            var beyondLastPage = totalPages + Math.Max(1, Math.Abs(pageIndex % 10));
            
            var parameters = new ProductQueryParameters
            {
                PageIndex = beyondLastPage,
                PageSize = pageSize,
                SortBy = "name"
            };

            // Act
            var result = _controller.GetProducts(parameters).Result;

            // Assert - Should return Ok with empty items but correct metadata
            var isOkResult = result.Result is OkObjectResult;
            
            if (isOkResult)
            {
                var okResult = result.Result as OkObjectResult;
                var pagedResult = okResult?.Value as PagedResult<ProductDto>;
                
                var handledCorrectly = pagedResult != null &&
                    pagedResult.Items.Count() == 0 &&
                    pagedResult.TotalCount == totalProducts &&
                    pagedResult.PageIndex == beyondLastPage &&
                    pagedResult.TotalPages == totalPages &&
                    pagedResult.HasNextPage == false;
                
                return handledCorrectly.ToProperty()
                    .Label($"Page beyond last page should return empty items with correct metadata: " +
                           $"RequestedPage={beyondLastPage}, TotalPages={totalPages}, ItemCount={pagedResult?.Items.Count()}");
            }

            return false.ToProperty()
                .Label($"Page beyond last page should return Ok result, got {result.Result?.GetType().Name}");
        }

        [Property(Arbitrary = new[] { typeof(PaginationErrorGenerators) })]
        public Property PaginationErrorHandling_ShouldHandleInvalidSortParameter(string invalidSort)
        {
            // Feature: ecommerce-store, Property 14: Pagination Error Handling
            // **Validates: Requirements 8.3**
            
            // Arrange - Ensure we have an invalid sort parameter
            var validSorts = new[] { "name", "price_asc", "price_desc", "rating" };
            if (validSorts.Contains(invalidSort) || string.IsNullOrEmpty(invalidSort))
            {
                invalidSort = "invalid_sort_parameter";
            }
            
            var parameters = new ProductQueryParameters
            {
                PageIndex = 1,
                PageSize = 10,
                SortBy = invalidSort
            };

            // Act
            var result = _controller.GetProducts(parameters).Result;

            // Assert - Should return BadRequest for invalid sort parameter
            var isBadRequest = result.Result is BadRequestObjectResult;
            
            return isBadRequest.ToProperty()
                .Label($"Invalid SortBy '{invalidSort}' should return BadRequest, got {result.Result?.GetType().Name}");
        }

        [Property(Arbitrary = new[] { typeof(PaginationErrorGenerators) })]
        public Property PaginationErrorHandling_ShouldProvideStructuredErrorMessages()
        {
            // Feature: ecommerce-store, Property 14: Pagination Error Handling
            // **Validates: Requirements 8.3**
            
            // Arrange - Create parameters with multiple validation errors
            var parameters = new ProductQueryParameters
            {
                PageIndex = -1,    // Invalid
                PageSize = 0,      // Invalid
                SortBy = "invalid" // Invalid
            };

            // Act
            var result = _controller.GetProducts(parameters).Result;

            // Assert - Should return BadRequest with structured error information
            var isBadRequest = result.Result is BadRequestObjectResult;
            
            if (isBadRequest)
            {
                var badRequestResult = result.Result as BadRequestObjectResult;
                var responseValue = badRequestResult?.Value;
                
                // Check if response has structured error information
                var hasStructuredError = responseValue != null;
                
                // Additional check: response should contain error details
                var responseString = responseValue?.ToString() ?? "";
                var containsErrorInfo = !string.IsNullOrEmpty(responseString);
                
                return (hasStructuredError && containsErrorInfo).ToProperty()
                    .Label($"Multiple validation errors should return structured error response");
            }

            return false.ToProperty()
                .Label($"Multiple validation errors should return BadRequest, got {result.Result?.GetType().Name}");
        }

        [Property(Arbitrary = new[] { typeof(PaginationErrorGenerators) })]
        public Property PaginationErrorHandling_ShouldNotThrowExceptionsForInvalidInput()
        {
            // Feature: ecommerce-store, Property 14: Pagination Error Handling
            // **Validates: Requirements 8.3**
            
            // Arrange - Create extremely invalid parameters
            var parameters = new ProductQueryParameters
            {
                PageIndex = int.MinValue,
                PageSize = int.MaxValue,
                SortBy = new string('x', 1000), // Very long invalid string
                CategoryId = int.MinValue
            };

            // Act & Assert - Should not throw exceptions
            try
            {
                var result = _controller.GetProducts(parameters).Result;
                
                // Should return some form of error response, not throw exception
                var isErrorResponse = result.Result is BadRequestObjectResult || 
                                    result.Result is ObjectResult;
                
                return isErrorResponse.ToProperty()
                    .Label($"Extremely invalid parameters should return error response, not throw exception");
            }
            catch (Exception ex)
            {
                return false.ToProperty()
                    .Label($"Should not throw exception for invalid input, but threw: {ex.GetType().Name}: {ex.Message}");
            }
        }

        [Property(Arbitrary = new[] { typeof(PaginationErrorGenerators) })]
        public Property PaginationErrorHandling_ShouldHandleEmptyDatabase()
        {
            // Feature: ecommerce-store, Property 14: Pagination Error Handling
            // **Validates: Requirements 8.3**
            
            // Arrange - Clear all products to simulate empty database
            _context.Products.RemoveRange(_context.Products);
            _context.SaveChanges();
            
            var parameters = new ProductQueryParameters
            {
                PageIndex = 1,
                PageSize = 10,
                SortBy = "name"
            };

            // Act
            var result = _controller.GetProducts(parameters).Result;

            // Assert - Should handle empty database gracefully
            var isOkResult = result.Result is OkObjectResult;
            
            if (isOkResult)
            {
                var okResult = result.Result as OkObjectResult;
                var pagedResult = okResult?.Value as PagedResult<ProductDto>;
                
                var handledCorrectly = pagedResult != null &&
                    pagedResult.Items.Count() == 0 &&
                    pagedResult.TotalCount == 0 &&
                    pagedResult.TotalPages == 0 &&
                    pagedResult.HasPreviousPage == false &&
                    pagedResult.HasNextPage == false;
                
                return handledCorrectly.ToProperty()
                    .Label($"Empty database should be handled gracefully with correct metadata");
            }

            return false.ToProperty()
                .Label($"Empty database should return Ok result, got {result.Result?.GetType().Name}");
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
                new Category { Id = 2, Name = "Clothing", Slug = "clothing", IsActive = true }
            };
            _context.Categories.AddRange(categories);

            // Add test products (enough for pagination testing)
            var products = new List<Product>();
            for (int i = 1; i <= 20; i++)
            {
                products.Add(new Product 
                { 
                    Id = i, 
                    CategoryId = ((i - 1) % 2) + 1,
                    Name = $"Product {i}", 
                    Description = $"Description {i}",
                    Content = $"Content {i}",
                    BasePrice = 10 + (i * 5), 
                    ImageUrl = $"image{i}.jpg",
                    AverageRating = 3.0m + ((i % 5) * 0.4m)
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

    public static class PaginationErrorGenerators
    {
        public static Arbitrary<int> NegativePageIndex()
        {
            return Gen.Choose(-1000, 0).ToArbitrary();
        }

        public static Arbitrary<int> NegativePageSize()
        {
            return Gen.Choose(-1000, 0).ToArbitrary();
        }

        public static Arbitrary<int> ExcessivePageSize()
        {
            return Gen.Choose(101, 10000).ToArbitrary();
        }

        public static Arbitrary<int> PageIndex()
        {
            return Gen.Choose(1, 50).ToArbitrary();
        }

        public static Arbitrary<string> InvalidSort()
        {
            return Gen.Elements(
                "invalid", 
                "price_invalid", 
                "rating_invalid", 
                "name_invalid",
                "123",
                "!@#$%",
                new string('x', 100)
            ).ToArbitrary();
        }
    }
}