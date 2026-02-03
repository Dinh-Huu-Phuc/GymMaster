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
    public class ApiEndpointPropertyTests : IDisposable
    {
        private readonly GymDbContext _context;
        private readonly ProductsController _controller;
        private readonly IProductRepository _repository;
        private readonly IMapper _mapper;
        private readonly Mock<IFilterService> _mockFilterService;
        private readonly Mock<ISortService> _mockSortService;
        private readonly IPricingService _pricingService;

        public ApiEndpointPropertyTests()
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

        [Property(Arbitrary = new[] { typeof(ApiEndpointGenerators) })]
        public Property ApiEndpointResponseStructure_GetProductsShouldReturnPagedResult(ProductQueryParameters parameters)
        {
            // Feature: ecommerce-store, Property 6: API Endpoint Response Structure
            // **Validates: Requirements 3.1, 3.2**
            
            // Arrange - Ensure valid parameters
            if (parameters.PageIndex <= 0) parameters.PageIndex = 1;
            if (parameters.PageSize <= 0 || parameters.PageSize > 100) parameters.PageSize = 10;
            if (string.IsNullOrEmpty(parameters.SortBy) || 
                !new[] { "name", "price_asc", "price_desc", "rating" }.Contains(parameters.SortBy))
            {
                parameters.SortBy = "name";
            }

            // Act
            var result = _controller.GetProducts(parameters).Result;

            // Assert - Check response structure
            var isOkResult = result.Result is OkObjectResult;
            if (!isOkResult)
            {
                return false.ToProperty().Label($"Expected OkObjectResult, got {result.Result?.GetType().Name}");
            }

            var okResult = result.Result as OkObjectResult;
            var pagedResult = okResult?.Value as PagedResult<ProductDto>;

            if (pagedResult == null)
            {
                return false.ToProperty().Label("Response value is not PagedResult<ProductDto>");
            }

            // Validate PagedResult structure
            var hasValidStructure = 
                pagedResult.Items != null &&
                pagedResult.TotalCount >= 0 &&
                pagedResult.PageIndex > 0 &&
                pagedResult.PageSize > 0 &&
                pagedResult.TotalPages >= 0 &&
                (pagedResult.HasPreviousPage == (pagedResult.PageIndex > 1)) &&
                (pagedResult.HasNextPage == (pagedResult.PageIndex < pagedResult.TotalPages));

            // Validate ProductDto structure for each item
            var allItemsValid = pagedResult.Items?.All(item => 
                item.Id > 0 &&
                !string.IsNullOrEmpty(item.Name) &&
                item.BasePrice >= 0 &&
                item.FinalPrice >= 0 &&
                item.AverageRating >= 0) ?? false;

            return (hasValidStructure && allItemsValid)
                .ToProperty()
                .Label($"API response structure invalid: HasValidStructure={hasValidStructure}, " +
                       $"AllItemsValid={allItemsValid}, ItemCount={pagedResult.Items?.Count() ?? 0}, " +
                       $"TotalCount={pagedResult.TotalCount}, PageIndex={pagedResult.PageIndex}");
        }

        [Property(Arbitrary = new[] { typeof(ApiEndpointGenerators) })]
        public Property ApiEndpointResponseStructure_GetProductByIdShouldReturnCorrectStructure(int productId)
        {
            // Feature: ecommerce-store, Property 6: API Endpoint Response Structure
            // **Validates: Requirements 3.1, 3.2**
            
            // Act
            var result = _controller.GetProduct(productId).Result;

            // Assert - Check response structure based on product existence
            if (productId <= 0)
            {
                // Should return BadRequest for invalid ID
                var isBadRequest = result.Result is BadRequestObjectResult;
                return isBadRequest
                    .ToProperty()
                    .Label($"Expected BadRequestObjectResult for invalid ID {productId}, got {result.Result?.GetType().Name}");
            }

            var existingProduct = _context.Products.FirstOrDefault(p => p.Id == productId);
            
            if (existingProduct == null)
            {
                // Should return NotFound for non-existent product
                var isNotFound = result.Result is NotFoundObjectResult;
                return isNotFound
                    .ToProperty()
                    .Label($"Expected NotFoundObjectResult for non-existent ID {productId}, got {result.Result?.GetType().Name}");
            }
            else
            {
                // Should return Ok with ProductDto for existing product
                var isOkResult = result.Result is OkObjectResult;
                if (!isOkResult)
                {
                    return false.ToProperty().Label($"Expected OkObjectResult for existing ID {productId}, got {result.Result?.GetType().Name}");
                }

                var okResult = result.Result as OkObjectResult;
                var productDto = okResult?.Value as ProductDto;

                if (productDto == null)
                {
                    return false.ToProperty().Label("Response value is not ProductDto");
                }

                // Validate ProductDto structure
                var hasValidStructure = 
                    productDto.Id == productId &&
                    !string.IsNullOrEmpty(productDto.Name) &&
                    productDto.BasePrice >= 0 &&
                    productDto.FinalPrice >= 0 &&
                    productDto.AverageRating >= 0;

                return hasValidStructure
                    .ToProperty()
                    .Label($"ProductDto structure invalid: Id={productDto.Id}, Name={productDto.Name}, " +
                           $"BasePrice={productDto.BasePrice}, FinalPrice={productDto.FinalPrice}");
            }
        }

        [Property(Arbitrary = new[] { typeof(ApiEndpointGenerators) })]
        public Property ApiEndpointResponseStructure_GetProductsByCategoryShouldReturnEnumerable(int categoryId)
        {
            // Feature: ecommerce-store, Property 6: API Endpoint Response Structure
            // **Validates: Requirements 3.1, 3.2**
            
            // Act
            var result = _controller.GetProductsByCategory(categoryId).Result;

            // Assert - Check response structure
            if (categoryId <= 0)
            {
                // Should return BadRequest for invalid category ID
                var isBadRequest = result.Result is BadRequestObjectResult;
                return isBadRequest
                    .ToProperty()
                    .Label($"Expected BadRequestObjectResult for invalid category ID {categoryId}, got {result.Result?.GetType().Name}");
            }

            // Should return Ok with IEnumerable<ProductDto>
            var isOkResult = result.Result is OkObjectResult;
            if (!isOkResult)
            {
                return false.ToProperty().Label($"Expected OkObjectResult for category ID {categoryId}, got {result.Result?.GetType().Name}");
            }

            var okResult = result.Result as OkObjectResult;
            var products = okResult?.Value as IEnumerable<ProductDto>;

            if (products == null)
            {
                return false.ToProperty().Label("Response value is not IEnumerable<ProductDto>");
            }

            // Validate that all returned products belong to the category and have valid structure
            var allProductsValid = products.All(product => 
                product.Id > 0 &&
                !string.IsNullOrEmpty(product.Name) &&
                product.BasePrice >= 0 &&
                product.FinalPrice >= 0 &&
                product.AverageRating >= 0 &&
                (product.Category == null || product.Category.Id == categoryId));

            return allProductsValid
                .ToProperty()
                .Label($"Products by category structure invalid: CategoryId={categoryId}, " +
                       $"ProductCount={products.Count()}, AllValid={allProductsValid}");
        }

        [Property(Arbitrary = new[] { typeof(ApiEndpointGenerators) })]
        public Property ApiEndpointResponseStructure_ShouldHandleInvalidParameters()
        {
            // Feature: ecommerce-store, Property 6: API Endpoint Response Structure
            // **Validates: Requirements 3.1, 3.2**
            
            // Arrange - Create invalid parameters
            var invalidParameters = new ProductQueryParameters
            {
                PageIndex = -1, // Invalid
                PageSize = 0,   // Invalid
                SortBy = "invalid_sort" // Invalid
            };

            // Act
            var result = _controller.GetProducts(invalidParameters).Result;

            // Assert - Should return BadRequest for invalid parameters
            var isBadRequest = result.Result is BadRequestObjectResult;
            
            if (isBadRequest)
            {
                var badRequestResult = result.Result as BadRequestObjectResult;
                var responseValue = badRequestResult?.Value;
                
                // Check if response has error structure
                var hasErrorStructure = responseValue != null;
                
                return hasErrorStructure
                    .ToProperty()
                    .Label($"Invalid parameters should return structured error response");
            }

            return false.ToProperty().Label($"Expected BadRequestObjectResult for invalid parameters, got {result.Result?.GetType().Name}");
        }

        [Property(Arbitrary = new[] { typeof(ApiEndpointGenerators) })]
        public Property ApiEndpointResponseStructure_ShouldReturnConsistentPaginationMetadata(int pageSize)
        {
            // Feature: ecommerce-store, Property 6: API Endpoint Response Structure
            // **Validates: Requirements 3.1, 3.2**
            
            // Arrange - Ensure valid page size
            pageSize = Math.Max(1, Math.Min(pageSize, 20));
            
            var parameters = new ProductQueryParameters
            {
                PageIndex = 1,
                PageSize = pageSize
            };

            // Act
            var result = _controller.GetProducts(parameters).Result;

            // Assert
            var isOkResult = result.Result is OkObjectResult;
            if (!isOkResult) return false.ToProperty();

            var okResult = result.Result as OkObjectResult;
            var pagedResult = okResult?.Value as PagedResult<ProductDto>;

            if (pagedResult == null) return false.ToProperty();

            // Validate pagination metadata consistency
            var totalProducts = _context.Products.Count();
            var expectedTotalPages = totalProducts == 0 ? 0 : (int)Math.Ceiling((double)totalProducts / pageSize);
            
            var metadataConsistent = 
                pagedResult.TotalCount == totalProducts &&
                pagedResult.PageIndex == 1 &&
                pagedResult.PageSize == pageSize &&
                pagedResult.TotalPages == expectedTotalPages &&
                pagedResult.HasPreviousPage == false &&
                pagedResult.HasNextPage == (expectedTotalPages > 1);

            return metadataConsistent
                .ToProperty()
                .Label($"Pagination metadata inconsistent: PageSize={pageSize}, " +
                       $"TotalProducts={totalProducts}, ExpectedPages={expectedTotalPages}, " +
                       $"ActualPages={pagedResult.TotalPages}, HasNext={pagedResult.HasNextPage}");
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

            // Add test products
            var products = new List<Product>();
            for (int i = 1; i <= 15; i++)
            {
                products.Add(new Product 
                { 
                    Id = i, 
                    CategoryId = ((i - 1) % 3) + 1,
                    Name = $"Product {i}", 
                    Description = $"Description {i}",
                    Content = $"Content {i}",
                    BasePrice = 10 + (i * 5), 
                    ImageUrl = $"image{i}.jpg",
                    AverageRating = 3.0m + ((i % 5) * 0.4m),
                    Category = categories[((i - 1) % 3)],
                    Discounts = new List<Discount>()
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

    public static class ApiEndpointGenerators
    {
        public static Arbitrary<ProductQueryParameters> ProductQueryParameters()
        {
            return Gen.Fresh(() => new ProductQueryParameters
            {
                CategoryId = Gen.Choose(0, 5).Select(x => x == 0 ? (int?)null : x).Sample(0, 1).First(),
                HasDiscount = Gen.Elements<bool?>(true, false, null).Sample(0, 1).First(),
                PageIndex = Gen.Choose(-2, 10).Sample(0, 1).First(), // Include invalid values
                PageSize = Gen.Choose(-1, 50).Sample(0, 1).First(), // Include invalid values
                SortBy = Gen.Elements("name", "price_asc", "price_desc", "rating", "invalid", null).Sample(0, 1).First()
            }).ToArbitrary();
        }

        public static Arbitrary<int> ProductId()
        {
            return Gen.Choose(-5, 20).ToArbitrary(); // Include invalid and non-existent IDs
        }

        public static Arbitrary<int> CategoryId()
        {
            return Gen.Choose(-2, 10).ToArbitrary(); // Include invalid and non-existent IDs
        }

        public static Arbitrary<int> PageSize()
        {
            return Gen.Choose(1, 25).ToArbitrary();
        }
    }
}