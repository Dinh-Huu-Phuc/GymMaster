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
    public class QueryParameterProcessingPropertyTests : IDisposable
    {
        private readonly GymDbContext _context;
        private readonly ProductsController _controller;
        private readonly Mock<IFilterService> _mockFilterService;
        private readonly Mock<ISortService> _mockSortService;
        private readonly IProductRepository _repository;
        private readonly IMapper _mapper;
        private readonly IPricingService _pricingService;

        public QueryParameterProcessingPropertyTests()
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
            
            // Setup mocks with verification capabilities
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

        [Property(Arbitrary = new[] { typeof(QueryParameterGenerators) })]
        public Property QueryParameterProcessing_ShouldPassCorrectParametersToFilterService(ProductQueryParameters parameters)
        {
            // Feature: ecommerce-store, Property 7: Query Parameter Processing
            // **Validates: Requirements 3.3, 3.4, 3.5, 3.6**
            
            // Arrange - Ensure valid parameters to avoid validation errors
            if (parameters.PageIndex <= 0) parameters.PageIndex = 1;
            if (parameters.PageSize <= 0 || parameters.PageSize > 100) parameters.PageSize = 10;
            if (string.IsNullOrEmpty(parameters.SortBy) || 
                !new[] { "name", "price_asc", "price_desc", "rating" }.Contains(parameters.SortBy))
            {
                parameters.SortBy = "name";
            }

            // Reset mocks to capture calls
            _mockFilterService.Reset();
            _mockSortService.Reset();
            
            _mockFilterService.Setup(x => x.ApplyFilters(It.IsAny<IQueryable<Product>>(), It.IsAny<ProductQueryParameters>()))
                .Returns<IQueryable<Product>, ProductQueryParameters>((query, _) => query);
            
            _mockSortService.Setup(x => x.ApplySorting(It.IsAny<IQueryable<Product>>(), It.IsAny<string>()))
                .Returns<IQueryable<Product>, string>((query, _) => query.OrderBy(p => p.Id));

            // Act
            var result = _controller.GetProducts(parameters).Result;

            // Assert - Verify that filter service was called with correct parameters
            _mockFilterService.Verify(x => x.ApplyFilters(
                It.IsAny<IQueryable<Product>>(), 
                It.Is<ProductQueryParameters>(p => 
                    p.CategoryId == parameters.CategoryId &&
                    p.HasDiscount == parameters.HasDiscount &&
                    p.PageIndex == parameters.PageIndex &&
                    p.PageSize == parameters.PageSize &&
                    p.SortBy == parameters.SortBy
                )), Times.Once);

            // Verify that sort service was called with correct sort parameter
            _mockSortService.Verify(x => x.ApplySorting(
                It.IsAny<IQueryable<Product>>(), 
                parameters.SortBy), Times.Once);

            return true.ToProperty()
                .Label($"Filter and sort services should be called with correct parameters: " +
                       $"CategoryId={parameters.CategoryId}, HasDiscount={parameters.HasDiscount}, " +
                       $"PageIndex={parameters.PageIndex}, PageSize={parameters.PageSize}, SortBy={parameters.SortBy}");
        }

        [Property(Arbitrary = new[] { typeof(QueryParameterGenerators) })]
        public Property QueryParameterProcessing_ShouldHandleCategoryIdParameter(int? categoryId)
        {
            // Feature: ecommerce-store, Property 7: Query Parameter Processing
            // **Validates: Requirements 3.3, 3.4, 3.5, 3.6**
            
            // Arrange
            var parameters = new ProductQueryParameters
            {
                CategoryId = categoryId,
                PageIndex = 1,
                PageSize = 10,
                SortBy = "name"
            };

            // Reset and setup mocks to track calls
            _mockFilterService.Reset();
            _mockSortService.Reset();
            
            _mockFilterService.Setup(x => x.ApplyFilters(It.IsAny<IQueryable<Product>>(), It.IsAny<ProductQueryParameters>()))
                .Returns<IQueryable<Product>, ProductQueryParameters>((query, _) => query);
            
            _mockSortService.Setup(x => x.ApplySorting(It.IsAny<IQueryable<Product>>(), It.IsAny<string>()))
                .Returns<IQueryable<Product>, string>((query, _) => query.OrderBy(p => p.Id));

            // Act
            var result = _controller.GetProducts(parameters).Result;

            // Assert - Verify categoryId parameter is processed correctly
            if (categoryId.HasValue && categoryId.Value <= 0)
            {
                // Invalid categoryId should result in validation error
                var isBadRequest = result.Result is BadRequestObjectResult;
                return isBadRequest.ToProperty()
                    .Label($"Invalid CategoryId {categoryId} should result in BadRequest");
            }
            else
            {
                // Valid or null categoryId should be passed to filter service
                _mockFilterService.Verify(x => x.ApplyFilters(
                    It.IsAny<IQueryable<Product>>(), 
                    It.Is<ProductQueryParameters>(p => p.CategoryId == categoryId)), Times.Once);

                return true.ToProperty()
                    .Label($"CategoryId {categoryId} should be processed correctly");
            }
        }

        [Property(Arbitrary = new[] { typeof(QueryParameterGenerators) })]
        public Property QueryParameterProcessing_ShouldHandleHasDiscountParameter(bool? hasDiscount)
        {
            // Feature: ecommerce-store, Property 7: Query Parameter Processing
            // **Validates: Requirements 3.3, 3.4, 3.5, 3.6**
            
            // Arrange
            var parameters = new ProductQueryParameters
            {
                HasDiscount = hasDiscount,
                PageIndex = 1,
                PageSize = 10,
                SortBy = "name"
            };

            // Reset and setup mocks
            _mockFilterService.Reset();
            _mockSortService.Reset();
            
            _mockFilterService.Setup(x => x.ApplyFilters(It.IsAny<IQueryable<Product>>(), It.IsAny<ProductQueryParameters>()))
                .Returns<IQueryable<Product>, ProductQueryParameters>((query, _) => query);
            
            _mockSortService.Setup(x => x.ApplySorting(It.IsAny<IQueryable<Product>>(), It.IsAny<string>()))
                .Returns<IQueryable<Product>, string>((query, _) => query.OrderBy(p => p.Id));

            // Act
            var result = _controller.GetProducts(parameters).Result;

            // Assert - Verify hasDiscount parameter is processed correctly
            _mockFilterService.Verify(x => x.ApplyFilters(
                It.IsAny<IQueryable<Product>>(), 
                It.Is<ProductQueryParameters>(p => p.HasDiscount == hasDiscount)), Times.Once);

            return true.ToProperty()
                .Label($"HasDiscount {hasDiscount} should be processed correctly");
        }

        [Property(Arbitrary = new[] { typeof(QueryParameterGenerators) })]
        public Property QueryParameterProcessing_ShouldHandlePaginationParameters(int pageIndex, int pageSize)
        {
            // Feature: ecommerce-store, Property 7: Query Parameter Processing
            // **Validates: Requirements 3.3, 3.4, 3.5, 3.6**
            
            // Arrange
            var parameters = new ProductQueryParameters
            {
                PageIndex = pageIndex,
                PageSize = pageSize,
                SortBy = "name"
            };

            // Act
            var result = _controller.GetProducts(parameters).Result;

            // Assert - Check pagination parameter validation
            if (pageIndex <= 0 || pageSize <= 0 || pageSize > 100)
            {
                // Invalid pagination parameters should result in validation error
                var isBadRequest = result.Result is BadRequestObjectResult;
                return isBadRequest.ToProperty()
                    .Label($"Invalid pagination parameters (PageIndex={pageIndex}, PageSize={pageSize}) should result in BadRequest");
            }
            else
            {
                // Valid pagination parameters should be processed
                var isOkResult = result.Result is OkObjectResult;
                if (isOkResult)
                {
                    var okResult = result.Result as OkObjectResult;
                    var pagedResult = okResult?.Value as PagedResult<ProductDto>;
                    
                    var paginationCorrect = pagedResult != null &&
                        pagedResult.PageIndex == pageIndex &&
                        pagedResult.PageSize == pageSize;

                    return paginationCorrect.ToProperty()
                        .Label($"Valid pagination parameters should be processed correctly: " +
                               $"Expected PageIndex={pageIndex}, Actual={pagedResult?.PageIndex}, " +
                               $"Expected PageSize={pageSize}, Actual={pagedResult?.PageSize}");
                }
                
                return false.ToProperty()
                    .Label($"Valid pagination parameters should return OkResult");
            }
        }

        [Property(Arbitrary = new[] { typeof(QueryParameterGenerators) })]
        public Property QueryParameterProcessing_ShouldHandleSortByParameter(string? sortBy)
        {
            // Feature: ecommerce-store, Property 7: Query Parameter Processing
            // **Validates: Requirements 3.3, 3.4, 3.5, 3.6**
            
            // Arrange
            var parameters = new ProductQueryParameters
            {
                PageIndex = 1,
                PageSize = 10,
                SortBy = sortBy
            };

            // Reset and setup mocks
            _mockFilterService.Reset();
            _mockSortService.Reset();
            
            _mockFilterService.Setup(x => x.ApplyFilters(It.IsAny<IQueryable<Product>>(), It.IsAny<ProductQueryParameters>()))
                .Returns<IQueryable<Product>, ProductQueryParameters>((query, _) => query);
            
            _mockSortService.Setup(x => x.ApplySorting(It.IsAny<IQueryable<Product>>(), It.IsAny<string>()))
                .Returns<IQueryable<Product>, string>((query, _) => query.OrderBy(p => p.Id));

            // Act
            var result = _controller.GetProducts(parameters).Result;

            // Assert - Check sortBy parameter validation
            var validSortValues = new[] { "name", "price_asc", "price_desc", "rating" };
            
            if (!string.IsNullOrEmpty(sortBy) && !validSortValues.Contains(sortBy))
            {
                // Invalid sortBy should result in validation error
                var isBadRequest = result.Result is BadRequestObjectResult;
                return isBadRequest.ToProperty()
                    .Label($"Invalid SortBy '{sortBy}' should result in BadRequest");
            }
            else
            {
                // Valid or null/empty sortBy should be processed
                // When sortBy is null or empty, the parameter object still has the value that was set
                // If null was explicitly set, it overrides the default
                var expectedSortBy = sortBy; // Pass exactly what was set, including null
                
                _mockSortService.Verify(x => x.ApplySorting(
                    It.IsAny<IQueryable<Product>>(), 
                    expectedSortBy), Times.Once);

                return true.ToProperty()
                    .Label($"SortBy '{sortBy}' should be processed as '{expectedSortBy}'");
            }
        }

        [Property(Arbitrary = new[] { typeof(QueryParameterGenerators) })]
        public Property QueryParameterProcessing_ShouldHandleDefaultValues()
        {
            // Feature: ecommerce-store, Property 7: Query Parameter Processing
            // **Validates: Requirements 3.3, 3.4, 3.5, 3.6**
            
            // Arrange - Use default constructor to get default values
            var parameters = new ProductQueryParameters();

            // Reset and setup mocks
            _mockFilterService.Reset();
            _mockSortService.Reset();
            
            _mockFilterService.Setup(x => x.ApplyFilters(It.IsAny<IQueryable<Product>>(), It.IsAny<ProductQueryParameters>()))
                .Returns<IQueryable<Product>, ProductQueryParameters>((query, _) => query);
            
            _mockSortService.Setup(x => x.ApplySorting(It.IsAny<IQueryable<Product>>(), It.IsAny<string>()))
                .Returns<IQueryable<Product>, string>((query, _) => query.OrderBy(p => p.Id));

            // Act
            var result = _controller.GetProducts(parameters).Result;

            // Assert - Verify default values are processed correctly
            var isOkResult = result.Result is OkObjectResult;
            if (!isOkResult)
            {
                return false.ToProperty().Label("Default parameters should result in OkResult");
            }

            var okResult = result.Result as OkObjectResult;
            var pagedResult = okResult?.Value as PagedResult<ProductDto>;

            var defaultsCorrect = pagedResult != null &&
                pagedResult.PageIndex == 1 && // Default PageIndex
                pagedResult.PageSize == 10;   // Default PageSize

            // Verify services were called with default values
            _mockFilterService.Verify(x => x.ApplyFilters(
                It.IsAny<IQueryable<Product>>(), 
                It.Is<ProductQueryParameters>(p => 
                    p.CategoryId == null &&
                    p.HasDiscount == null &&
                    p.PageIndex == 1 &&
                    p.PageSize == 10 &&
                    p.SortBy == "name"
                )), Times.Once);

            _mockSortService.Verify(x => x.ApplySorting(
                It.IsAny<IQueryable<Product>>(), 
                "name"), Times.Once);

            return defaultsCorrect.ToProperty()
                .Label($"Default parameters should be processed correctly: " +
                       $"PageIndex={pagedResult?.PageIndex}, PageSize={pagedResult?.PageSize}");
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

            // Add test products
            var products = new List<Product>
            {
                new Product { Id = 1, CategoryId = 1, Name = "Laptop", BasePrice = 1000, AverageRating = 4.5m },
                new Product { Id = 2, CategoryId = 1, Name = "Phone", BasePrice = 800, AverageRating = 4.2m },
                new Product { Id = 3, CategoryId = 2, Name = "Shirt", BasePrice = 50, AverageRating = 4.0m },
                new Product { Id = 4, CategoryId = 2, Name = "Pants", BasePrice = 80, AverageRating = 4.3m }
            };
            _context.Products.AddRange(products);

            await _context.SaveChangesAsync();
        }

        public void Dispose()
        {
            _context.Dispose();
        }
    }

    public static class QueryParameterGenerators
    {
        public static Arbitrary<ProductQueryParameters> ProductQueryParameters()
        {
            return Gen.Fresh(() => new ProductQueryParameters
            {
                CategoryId = Gen.Choose(-2, 5).Select(x => x <= 0 ? (int?)null : x).Sample(0, 1).First(),
                HasDiscount = Gen.Elements<bool?>(true, false, null).Sample(0, 1).First(),
                PageIndex = Gen.Choose(-2, 10).Sample(0, 1).First(),
                PageSize = Gen.Choose(-1, 150).Sample(0, 1).First(), // Include invalid values
                SortBy = Gen.Elements("name", "price_asc", "price_desc", "rating", "invalid", null, "").Sample(0, 1).First()
            }).ToArbitrary();
        }

        public static Arbitrary<int?> CategoryId()
        {
            return Gen.Choose(-2, 5).Select(x => x <= 0 ? (int?)null : x).ToArbitrary();
        }

        public static Arbitrary<bool?> HasDiscount()
        {
            return Gen.Elements<bool?>(true, false, null).ToArbitrary();
        }

        public static Arbitrary<int> PageIndex()
        {
            return Gen.Choose(-2, 10).ToArbitrary();
        }

        public static Arbitrary<int> PageSize()
        {
            return Gen.Choose(-1, 150).ToArbitrary();
        }

        public static Arbitrary<string?> SortBy()
        {
            return Gen.Elements("name", "price_asc", "price_desc", "rating", "invalid", null, "").ToArbitrary();
        }
    }
}