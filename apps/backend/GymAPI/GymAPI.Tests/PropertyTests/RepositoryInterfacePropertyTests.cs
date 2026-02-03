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
    public class RepositoryInterfacePropertyTests : IDisposable
    {
        private readonly GymDbContext _context;
        private readonly IProductRepository _repository;
        private readonly Mock<IFilterService> _mockFilterService;
        private readonly Mock<ISortService> _mockSortService;

        public RepositoryInterfacePropertyTests()
        {
            // Setup in-memory database
            var options = new DbContextOptionsBuilder<GymDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;
            
            _context = new GymDbContext(options);
            
            // Setup mocks
            _mockFilterService = new Mock<IFilterService>();
            _mockSortService = new Mock<ISortService>();
            
            // Setup default mock behavior
            _mockFilterService.Setup(x => x.ApplyFilters(It.IsAny<IQueryable<Product>>(), It.IsAny<ProductQueryParameters>()))
                .Returns<IQueryable<Product>, ProductQueryParameters>((query, _) => query);
            
            _mockSortService.Setup(x => x.ApplySorting(It.IsAny<IQueryable<Product>>(), It.IsAny<string>()))
                .Returns<IQueryable<Product>, string>((query, _) => query.OrderBy(p => p.Id));
            
            _repository = new ProductRepository(_context, _mockFilterService.Object, _mockSortService.Object);
        }

        [Property(Arbitrary = new[] { typeof(RepositoryGenerators) })]
        public Property RepositoryInterfaceCompliance_ShouldImplementAllMethods()
        {
            // Feature: ecommerce-store, Property 3: Repository Interface Compliance
            // **Validates: Requirements 2.1, 2.2**
            
            // Act & Assert - Check that ProductRepository implements IProductRepository
            var implementsInterface = _repository is IProductRepository;
            
            // Check that all interface methods are implemented
            var interfaceType = typeof(IProductRepository);
            var implementationType = typeof(ProductRepository);
            
            var interfaceMethods = interfaceType.GetMethods();
            var hasAllMethods = interfaceMethods.All(method => 
                implementationType.GetMethod(method.Name, method.GetParameters().Select(p => p.ParameterType).ToArray()) != null);
            
            return (implementsInterface && hasAllMethods)
                .ToProperty()
                .Label($"Repository interface compliance failed: ImplementsInterface={implementsInterface}, HasAllMethods={hasAllMethods}");
        }

        [Property(Arbitrary = new[] { typeof(RepositoryGenerators) })]
        public Property RepositoryInterfaceCompliance_GetProductsAsyncShouldReturnPagedResult(ProductQueryParameters parameters)
        {
            // Feature: ecommerce-store, Property 3: Repository Interface Compliance
            // **Validates: Requirements 2.1, 2.2**
            
            // Arrange - Add test data
            SeedTestData().Wait();
            
            // Ensure valid parameters
            if (parameters.PageIndex <= 0) parameters.PageIndex = 1;
            if (parameters.PageSize <= 0) parameters.PageSize = 10;
            if (parameters.PageSize > 100) parameters.PageSize = 100;

            // Act
            var result = _repository.GetProductsAsync(parameters).Result;

            // Assert
            var isValidPagedResult = 
                result != null &&
                result.Items != null &&
                result.TotalCount >= 0 &&
                result.PageIndex == parameters.PageIndex &&
                result.PageSize == parameters.PageSize &&
                result.TotalPages >= 0 &&
                (result.HasPreviousPage == (parameters.PageIndex > 1)) &&
                (result.HasNextPage == (parameters.PageIndex < result.TotalPages));

            return isValidPagedResult
                .ToProperty()
                .Label($"GetProductsAsync should return valid PagedResult: " +
                       $"Result null={result == null}, Items null={result?.Items == null}, " +
                       $"TotalCount={result?.TotalCount}, PageIndex={result?.PageIndex}, " +
                       $"PageSize={result?.PageSize}, TotalPages={result?.TotalPages}");
        }

        [Property(Arbitrary = new[] { typeof(RepositoryGenerators) })]
        public Property RepositoryInterfaceCompliance_GetProductByIdAsyncShouldReturnProductOrNull(int productId)
        {
            // Feature: ecommerce-store, Property 3: Repository Interface Compliance
            // **Validates: Requirements 2.1, 2.2**
            
            // Arrange - Add test data
            SeedTestData().Wait();
            
            // Act
            var result = _repository.GetProductByIdAsync(productId).Result;

            // Assert - Should return Product or null, never throw exception for valid ID
            var isValidResult = true; // If we get here without exception, it's valid
            
            if (result != null)
            {
                // If product is returned, it should have the correct ID
                isValidResult = result.Id == productId;
            }

            return isValidResult
                .ToProperty()
                .Label($"GetProductByIdAsync should return valid result for ID {productId}: " +
                       $"Result={result?.Id}, Expected={productId}");
        }

        [Property(Arbitrary = new[] { typeof(RepositoryGenerators) })]
        public Property RepositoryInterfaceCompliance_GetProductsByCategoryAsyncShouldReturnEnumerable(int categoryId)
        {
            // Feature: ecommerce-store, Property 3: Repository Interface Compliance
            // **Validates: Requirements 2.1, 2.2**
            
            // Arrange - Add test data
            SeedTestData().Wait();
            
            // Act
            var result = _repository.GetProductsByCategoryAsync(categoryId).Result;

            // Assert - Should return IEnumerable<Product>, never null
            var isValidResult = result != null;
            
            if (result != null)
            {
                // All returned products should belong to the specified category
                var allBelongToCategory = result.All(p => p.CategoryId == categoryId);
                isValidResult = isValidResult && allBelongToCategory;
            }

            return isValidResult
                .ToProperty()
                .Label($"GetProductsByCategoryAsync should return valid enumerable for category {categoryId}: " +
                       $"Result null={result == null}");
        }

        [Property(Arbitrary = new[] { typeof(RepositoryGenerators) })]
        public Property RepositoryInterfaceCompliance_ShouldCallFilterAndSortServices(ProductQueryParameters parameters)
        {
            // Feature: ecommerce-store, Property 3: Repository Interface Compliance
            // **Validates: Requirements 2.1, 2.2**
            
            // Arrange - Add test data and reset mocks
            SeedTestData().Wait();
            _mockFilterService.Reset();
            _mockSortService.Reset();
            
            // Setup mocks to return the query as-is
            _mockFilterService.Setup(x => x.ApplyFilters(It.IsAny<IQueryable<Product>>(), It.IsAny<ProductQueryParameters>()))
                .Returns<IQueryable<Product>, ProductQueryParameters>((query, _) => query);
            
            _mockSortService.Setup(x => x.ApplySorting(It.IsAny<IQueryable<Product>>(), It.IsAny<string>()))
                .Returns<IQueryable<Product>, string>((query, _) => query.OrderBy(p => p.Id));
            
            // Ensure valid parameters
            if (parameters.PageIndex <= 0) parameters.PageIndex = 1;
            if (parameters.PageSize <= 0) parameters.PageSize = 10;
            if (parameters.PageSize > 100) parameters.PageSize = 100;

            // Act
            _repository.GetProductsAsync(parameters).Wait();

            // Assert - Should call both filter and sort services
            var filterServiceCalled = _mockFilterService.Invocations.Count > 0;
            var sortServiceCalled = _mockSortService.Invocations.Count > 0;

            return (filterServiceCalled && sortServiceCalled)
                .ToProperty()
                .Label($"Repository should call filter and sort services: " +
                       $"FilterCalled={filterServiceCalled}, SortCalled={sortServiceCalled}");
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
            var products = new List<Product>
            {
                new Product { Id = 1, CategoryId = 1, Name = "Laptop", BasePrice = 1000, AverageRating = 4.5m },
                new Product { Id = 2, CategoryId = 1, Name = "Phone", BasePrice = 800, AverageRating = 4.2m },
                new Product { Id = 3, CategoryId = 2, Name = "Shirt", BasePrice = 50, AverageRating = 4.0m },
                new Product { Id = 4, CategoryId = 2, Name = "Pants", BasePrice = 80, AverageRating = 4.3m },
                new Product { Id = 5, CategoryId = 3, Name = "Novel", BasePrice = 20, AverageRating = 4.8m }
            };
            _context.Products.AddRange(products);

            await _context.SaveChangesAsync();
        }

        public void Dispose()
        {
            _context.Dispose();
        }
    }

    public static class RepositoryGenerators
    {
        public static Arbitrary<ProductQueryParameters> ProductQueryParameters()
        {
            return Gen.Fresh(() => new ProductQueryParameters
            {
                CategoryId = Gen.Choose(0, 5).Select(x => x == 0 ? (int?)null : x).Sample(0, 1).First(),
                HasDiscount = Gen.Elements<bool?>(true, false, null).Sample(0, 1).First(),
                PageIndex = Gen.Choose(1, 10).Sample(0, 1).First(),
                PageSize = Gen.Choose(1, 50).Sample(0, 1).First(),
                SortBy = Gen.Elements("name", "price_asc", "price_desc", "rating", null).Sample(0, 1).First()
            }).ToArbitrary();
        }

        public static Arbitrary<int> ProductId()
        {
            return Gen.Choose(1, 10).ToArbitrary();
        }

        public static Arbitrary<int> CategoryId()
        {
            return Gen.Choose(1, 5).ToArbitrary();
        }
    }
}