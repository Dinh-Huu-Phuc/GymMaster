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
    public class DtoRelationshipPropertyTests : IDisposable
    {
        private readonly GymDbContext _context;
        private readonly ProductsController _controller;
        private readonly IProductRepository _repository;
        private readonly IMapper _mapper;
        private readonly Mock<IFilterService> _mockFilterService;
        private readonly Mock<ISortService> _mockSortService;
        private readonly IPricingService _pricingService;

        public DtoRelationshipPropertyTests()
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

        [Property(Arbitrary = new[] { typeof(DtoRelationshipGenerators) })]
        public Property DtoRelationshipInclusion_ShouldIncludeCategoryInformation()
        {
            // Feature: ecommerce-store, Property 12: DTO Relationship Inclusion
            // **Validates: Requirements 5.4, 5.5**
            
            // Arrange
            var parameters = new ProductQueryParameters
            {
                PageIndex = 1,
                PageSize = 10,
                SortBy = "name"
            };

            // Act
            var result = _controller.GetProducts(parameters).Result;

            // Assert
            var isOkResult = result.Result is OkObjectResult;
            if (!isOkResult)
            {
                return false.ToProperty().Label("Expected OkObjectResult");
            }

            var okResult = result.Result as OkObjectResult;
            var pagedResult = okResult?.Value as PagedResult<ProductDto>;

            if (pagedResult == null || !pagedResult.Items.Any())
            {
                return true.ToProperty().Label("No products to test");
            }

            // Verify that all products have category information included
            var allHaveCategoryInfo = pagedResult.Items.All(product => 
                product.Category != null &&
                product.Category.Id > 0 &&
                !string.IsNullOrEmpty(product.Category.Name) &&
                !string.IsNullOrEmpty(product.Category.Slug));

            return allHaveCategoryInfo.ToProperty()
                .Label($"All products should have complete category information: " +
                       $"ProductCount={pagedResult.Items.Count()}, " +
                       $"AllHaveCategoryInfo={allHaveCategoryInfo}");
        }

        [Property(Arbitrary = new[] { typeof(DtoRelationshipGenerators) })]
        public Property DtoRelationshipInclusion_ShouldIncludeDiscountInformationWhenApplicable()
        {
            // Feature: ecommerce-store, Property 12: DTO Relationship Inclusion
            // **Validates: Requirements 5.4, 5.5**
            
            // Arrange
            var parameters = new ProductQueryParameters
            {
                PageIndex = 1,
                PageSize = 20, // Get more products to test discount scenarios
                SortBy = "name"
            };

            // Act
            var result = _controller.GetProducts(parameters).Result;

            // Assert
            var isOkResult = result.Result is OkObjectResult;
            if (!isOkResult)
            {
                return false.ToProperty().Label("Expected OkObjectResult");
            }

            var okResult = result.Result as OkObjectResult;
            var pagedResult = okResult?.Value as PagedResult<ProductDto>;

            if (pagedResult == null || !pagedResult.Items.Any())
            {
                return true.ToProperty().Label("No products to test");
            }

            // Check products with active discounts
            var productsWithActiveDiscounts = pagedResult.Items.Where(p => p.IsOnSale).ToList();
            var productsWithoutActiveDiscounts = pagedResult.Items.Where(p => !p.IsOnSale).ToList();

            // Products on sale should have discount information
            var saleProductsHaveDiscountInfo = productsWithActiveDiscounts.All(product =>
                product.ActiveDiscount != null &&
                product.ActiveDiscount.Id > 0 &&
                product.ActiveDiscount.DiscountPercent > 0);

            // Products not on sale should not have active discount information
            var nonSaleProductsNoActiveDiscount = productsWithoutActiveDiscounts.All(product =>
                product.ActiveDiscount == null);

            return (saleProductsHaveDiscountInfo && nonSaleProductsNoActiveDiscount).ToProperty()
                .Label($"Discount information should be included correctly: " +
                       $"SaleProducts={productsWithActiveDiscounts.Count}, " +
                       $"NonSaleProducts={productsWithoutActiveDiscounts.Count}, " +
                       $"SaleProductsHaveDiscountInfo={saleProductsHaveDiscountInfo}, " +
                       $"NonSaleProductsNoActiveDiscount={nonSaleProductsNoActiveDiscount}");
        }

        [Property(Arbitrary = new[] { typeof(DtoRelationshipGenerators) })]
        public Property DtoRelationshipInclusion_ShouldIncludeVariantInformation()
        {
            // Feature: ecommerce-store, Property 12: DTO Relationship Inclusion
            // **Validates: Requirements 5.4, 5.5**
            
            // Arrange
            var parameters = new ProductQueryParameters
            {
                PageIndex = 1,
                PageSize = 10,
                SortBy = "name"
            };

            // Act
            var result = _controller.GetProducts(parameters).Result;

            // Assert
            var isOkResult = result.Result is OkObjectResult;
            if (!isOkResult)
            {
                return false.ToProperty().Label("Expected OkObjectResult");
            }

            var okResult = result.Result as OkObjectResult;
            var pagedResult = okResult?.Value as PagedResult<ProductDto>;

            if (pagedResult == null || !pagedResult.Items.Any())
            {
                return true.ToProperty().Label("No products to test");
            }

            // Verify that products have variant information (even if empty collection)
            var allHaveVariantInfo = pagedResult.Items.All(product => 
                product.Variants != null);

            // Check products that should have variants
            var productsWithVariants = pagedResult.Items.Where(p => p.Variants.Any()).ToList();
            var variantsHaveCompleteInfo = productsWithVariants.All(product =>
                product.Variants.All(variant =>
                    variant.Id > 0 &&
                    !string.IsNullOrEmpty(variant.Size) &&
                    !string.IsNullOrEmpty(variant.Color) &&
                    variant.StockQuantity >= 0));

            return (allHaveVariantInfo && variantsHaveCompleteInfo).ToProperty()
                .Label($"Variant information should be included correctly: " +
                       $"AllHaveVariantInfo={allHaveVariantInfo}, " +
                       $"ProductsWithVariants={productsWithVariants.Count}, " +
                       $"VariantsHaveCompleteInfo={variantsHaveCompleteInfo}");
        }

        [Property(Arbitrary = new[] { typeof(DtoRelationshipGenerators) })]
        public Property DtoRelationshipInclusion_GetProductByIdShouldIncludeAllRelationships(int productId)
        {
            // Feature: ecommerce-store, Property 12: DTO Relationship Inclusion
            // **Validates: Requirements 5.4, 5.5**
            
            // Arrange - Use existing product IDs
            var existingProductIds = _context.Products.Select(p => p.Id).ToList();
            if (!existingProductIds.Any())
            {
                return true.ToProperty().Label("No products to test");
            }

            var testProductId = existingProductIds[Math.Abs(productId) % existingProductIds.Count];

            // Act
            var result = _controller.GetProduct(testProductId).Result;

            // Assert
            var isOkResult = result.Result is OkObjectResult;
            if (!isOkResult)
            {
                return false.ToProperty().Label($"Expected OkObjectResult for product ID {testProductId}");
            }

            var okResult = result.Result as OkObjectResult;
            var productDto = okResult?.Value as ProductDto;

            if (productDto == null)
            {
                return false.ToProperty().Label("Expected ProductDto");
            }

            // Verify all relationships are included
            var hasCategoryInfo = productDto.Category != null &&
                productDto.Category.Id > 0 &&
                !string.IsNullOrEmpty(productDto.Category.Name);

            var hasVariantInfo = productDto.Variants != null;

            var hasCorrectDiscountInfo = productDto.IsOnSale ? 
                (productDto.ActiveDiscount != null && productDto.ActiveDiscount.Id > 0) :
                (productDto.ActiveDiscount == null);

            return (hasCategoryInfo && hasVariantInfo && hasCorrectDiscountInfo).ToProperty()
                .Label($"Product {testProductId} should have complete relationship information: " +
                       $"HasCategoryInfo={hasCategoryInfo}, HasVariantInfo={hasVariantInfo}, " +
                       $"HasCorrectDiscountInfo={hasCorrectDiscountInfo}, IsOnSale={productDto.IsOnSale}");
        }

        [Property(Arbitrary = new[] { typeof(DtoRelationshipGenerators) })]
        public Property DtoRelationshipInclusion_GetProductsByCategoryShouldIncludeRelationships(int categoryId)
        {
            // Feature: ecommerce-store, Property 12: DTO Relationship Inclusion
            // **Validates: Requirements 5.4, 5.5**
            
            // Arrange - Use existing category IDs
            var existingCategoryIds = _context.Categories.Select(c => c.Id).ToList();
            if (!existingCategoryIds.Any())
            {
                return true.ToProperty().Label("No categories to test");
            }

            var testCategoryId = existingCategoryIds[Math.Abs(categoryId) % existingCategoryIds.Count];

            // Act
            var result = _controller.GetProductsByCategory(testCategoryId).Result;

            // Assert
            var isOkResult = result.Result is OkObjectResult;
            if (!isOkResult)
            {
                return false.ToProperty().Label($"Expected OkObjectResult for category ID {testCategoryId}");
            }

            var okResult = result.Result as OkObjectResult;
            var products = okResult?.Value as IEnumerable<ProductDto>;

            if (products == null || !products.Any())
            {
                return true.ToProperty().Label("No products in category to test");
            }

            // Verify all products have complete relationship information
            var allHaveCompleteInfo = products.All(product =>
                product.Category != null &&
                product.Category.Id == testCategoryId &&
                !string.IsNullOrEmpty(product.Category.Name) &&
                product.Variants != null &&
                (product.IsOnSale ? (product.ActiveDiscount != null) : (product.ActiveDiscount == null)));

            return allHaveCompleteInfo.ToProperty()
                .Label($"All products in category {testCategoryId} should have complete relationship information: " +
                       $"ProductCount={products.Count()}, AllHaveCompleteInfo={allHaveCompleteInfo}");
        }

        [Property(Arbitrary = new[] { typeof(DtoRelationshipGenerators) })]
        public Property DtoRelationshipInclusion_ShouldMaintainRelationshipConsistency()
        {
            // Feature: ecommerce-store, Property 12: DTO Relationship Inclusion
            // **Validates: Requirements 5.4, 5.5**
            
            // Arrange
            var parameters = new ProductQueryParameters
            {
                PageIndex = 1,
                PageSize = 15,
                SortBy = "name"
            };

            // Act
            var result = _controller.GetProducts(parameters).Result;

            // Assert
            var isOkResult = result.Result is OkObjectResult;
            if (!isOkResult)
            {
                return false.ToProperty().Label("Expected OkObjectResult");
            }

            var okResult = result.Result as OkObjectResult;
            var pagedResult = okResult?.Value as PagedResult<ProductDto>;

            if (pagedResult == null || !pagedResult.Items.Any())
            {
                return true.ToProperty().Label("No products to test");
            }

            // Verify relationship consistency
            var relationshipConsistency = pagedResult.Items.All(product =>
            {
                // Category consistency
                var categoryConsistent = product.Category != null;

                // Discount consistency - if IsOnSale is true, should have ActiveDiscount
                var discountConsistent = product.IsOnSale == (product.ActiveDiscount != null);

                // Price consistency - FinalPrice should be calculated correctly
                var priceConsistent = product.FinalPrice <= product.BasePrice; // With discounts, final should be <= base

                // Variant consistency - Variants collection should not be null
                var variantConsistent = product.Variants != null;

                return categoryConsistent && discountConsistent && priceConsistent && variantConsistent;
            });

            return relationshipConsistency.ToProperty()
                .Label($"All products should have consistent relationship information: " +
                       $"ProductCount={pagedResult.Items.Count()}, " +
                       $"RelationshipConsistency={relationshipConsistency}");
        }

        private async Task SeedTestData()
        {
            // Clear existing data
            _context.Products.RemoveRange(_context.Products);
            _context.Categories.RemoveRange(_context.Categories);
            _context.Discounts.RemoveRange(_context.Discounts);
            _context.ProductVariants.RemoveRange(_context.ProductVariants);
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
            
            _context.Discounts.AddRange(activeDiscount, expiredDiscount);

            // Add test products with relationships
            var products = new List<Product>
            {
                // Electronics with active discount
                new Product 
                { 
                    Id = 1, 
                    CategoryId = 1, 
                    Name = "Laptop", 
                    Description = "Gaming Laptop",
                    Content = "High-performance gaming laptop",
                    BasePrice = 1000, 
                    ImageUrl = "laptop.jpg",
                    AverageRating = 4.5m, 
                    Category = categories[0],
                    Discounts = new List<Discount> { activeDiscount }
                },
                // Electronics without discount
                new Product 
                { 
                    Id = 2, 
                    CategoryId = 1, 
                    Name = "Phone", 
                    Description = "Smartphone",
                    Content = "Latest smartphone",
                    BasePrice = 800, 
                    ImageUrl = "phone.jpg",
                    AverageRating = 4.2m, 
                    Category = categories[0],
                    Discounts = new List<Discount>()
                },
                // Clothing with expired discount (no active discount)
                new Product 
                { 
                    Id = 3, 
                    CategoryId = 2, 
                    Name = "Shirt", 
                    Description = "Cotton Shirt",
                    Content = "Comfortable cotton shirt",
                    BasePrice = 50, 
                    ImageUrl = "shirt.jpg",
                    AverageRating = 4.0m, 
                    Category = categories[1],
                    Discounts = new List<Discount> { expiredDiscount }
                },
                // Books with active discount
                new Product 
                { 
                    Id = 4, 
                    CategoryId = 3, 
                    Name = "Novel", 
                    Description = "Fiction Novel",
                    Content = "Bestselling fiction novel",
                    BasePrice = 20, 
                    ImageUrl = "novel.jpg",
                    AverageRating = 4.8m, 
                    Category = categories[2],
                    Discounts = new List<Discount> { activeDiscount }
                }
            };
            _context.Products.AddRange(products);

            // Add product variants
            var variants = new List<ProductVariant>
            {
                new ProductVariant { Id = 1, ProductId = 1, Size = "15-inch", Color = "Black", PriceModifier = 0, StockQuantity = 10, Product = products[0] },
                new ProductVariant { Id = 2, ProductId = 1, Size = "17-inch", Color = "Silver", PriceModifier = 200, StockQuantity = 5, Product = products[0] },
                new ProductVariant { Id = 3, ProductId = 3, Size = "M", Color = "Blue", PriceModifier = 0, StockQuantity = 20, Product = products[2] },
                new ProductVariant { Id = 4, ProductId = 3, Size = "L", Color = "Red", PriceModifier = 5, StockQuantity = 15, Product = products[2] }
            };
            _context.ProductVariants.AddRange(variants);

            // Update products with variants
            products[0].Variants = new List<ProductVariant> { variants[0], variants[1] };
            products[2].Variants = new List<ProductVariant> { variants[2], variants[3] };

            await _context.SaveChangesAsync();
        }

        public void Dispose()
        {
            _context.Dispose();
        }
    }

    public static class DtoRelationshipGenerators
    {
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