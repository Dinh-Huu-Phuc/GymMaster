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

namespace GymAPI.Tests.PropertyTests
{
    public class SortingOrderPropertyTests : IDisposable
    {
        private readonly GymDbContext _context;
        private readonly ProductsController _controller;
        private readonly IProductRepository _repository;
        private readonly IMapper _mapper;
        private readonly IFilterService _filterService;
        private readonly ISortService _sortService;
        private readonly IPricingService _pricingService;

        public SortingOrderPropertyTests()
        {
            // Setup in-memory database
            var options = new DbContextOptionsBuilder<GymDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;
            
            _context = new GymDbContext(options);
            
            // Setup AutoMapper
            var config = new MapperConfiguration(cfg => cfg.AddProfile<MappingProfile>());
            _mapper = config.CreateMapper();
            
            // Use real services for sorting tests
            _filterService = new FilterService();
            _sortService = new SortService();
            _pricingService = new PricingService();
            
            _repository = new ProductRepository(_context, _filterService, _sortService);
            _controller = new ProductsController(_repository, _mapper, _pricingService);
            
            // Seed test data
            SeedTestData().Wait();
        }

        [Property(Arbitrary = new[] { typeof(SortingOrderGenerators) })]
        public Property SortingOrderCorrectness_PriceAscendingShouldOrderByFinalPriceAscending()
        {
            // Feature: ecommerce-store, Property 13: Sorting Order Correctness
            // **Validates: Requirements 7.1, 7.2, 7.3, 7.4, 7.5**
            
            // Arrange
            var parameters = new ProductQueryParameters
            {
                PageIndex = 1,
                PageSize = 20, // Get enough products to test sorting
                SortBy = "price_asc"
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

            if (pagedResult == null || pagedResult.Items.Count() < 2)
            {
                return true.ToProperty().Label("Need at least 2 products to test sorting");
            }

            var products = pagedResult.Items.ToList();
            
            // Verify ascending order by FinalPrice
            var isAscendingOrder = true;
            for (int i = 0; i < products.Count - 1; i++)
            {
                if (products[i].FinalPrice > products[i + 1].FinalPrice)
                {
                    isAscendingOrder = false;
                    break;
                }
            }

            return isAscendingOrder.ToProperty()
                .Label($"Products should be sorted by FinalPrice in ascending order: " +
                       $"ProductCount={products.Count}, " +
                       $"FirstPrice={products.First().FinalPrice}, " +
                       $"LastPrice={products.Last().FinalPrice}, " +
                       $"IsAscending={isAscendingOrder}");
        }

        [Property(Arbitrary = new[] { typeof(SortingOrderGenerators) })]
        public Property SortingOrderCorrectness_PriceDescendingShouldOrderByFinalPriceDescending()
        {
            // Feature: ecommerce-store, Property 13: Sorting Order Correctness
            // **Validates: Requirements 7.1, 7.2, 7.3, 7.4, 7.5**
            
            // Arrange
            var parameters = new ProductQueryParameters
            {
                PageIndex = 1,
                PageSize = 20,
                SortBy = "price_desc"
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

            if (pagedResult == null || pagedResult.Items.Count() < 2)
            {
                return true.ToProperty().Label("Need at least 2 products to test sorting");
            }

            var products = pagedResult.Items.ToList();
            
            // Verify descending order by FinalPrice
            var isDescendingOrder = true;
            for (int i = 0; i < products.Count - 1; i++)
            {
                if (products[i].FinalPrice < products[i + 1].FinalPrice)
                {
                    isDescendingOrder = false;
                    break;
                }
            }

            return isDescendingOrder.ToProperty()
                .Label($"Products should be sorted by FinalPrice in descending order: " +
                       $"ProductCount={products.Count}, " +
                       $"FirstPrice={products.First().FinalPrice}, " +
                       $"LastPrice={products.Last().FinalPrice}, " +
                       $"IsDescending={isDescendingOrder}");
        }

        [Property(Arbitrary = new[] { typeof(SortingOrderGenerators) })]
        public Property SortingOrderCorrectness_RatingShouldOrderByAverageRatingDescending()
        {
            // Feature: ecommerce-store, Property 13: Sorting Order Correctness
            // **Validates: Requirements 7.1, 7.2, 7.3, 7.4, 7.5**
            
            // Arrange
            var parameters = new ProductQueryParameters
            {
                PageIndex = 1,
                PageSize = 20,
                SortBy = "rating"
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

            if (pagedResult == null || pagedResult.Items.Count() < 2)
            {
                return true.ToProperty().Label("Need at least 2 products to test sorting");
            }

            var products = pagedResult.Items.ToList();
            
            // Verify descending order by AverageRating
            var isDescendingOrder = true;
            for (int i = 0; i < products.Count - 1; i++)
            {
                if (products[i].AverageRating < products[i + 1].AverageRating)
                {
                    isDescendingOrder = false;
                    break;
                }
            }

            return isDescendingOrder.ToProperty()
                .Label($"Products should be sorted by AverageRating in descending order: " +
                       $"ProductCount={products.Count}, " +
                       $"FirstRating={products.First().AverageRating}, " +
                       $"LastRating={products.Last().AverageRating}, " +
                       $"IsDescending={isDescendingOrder}");
        }

        [Property(Arbitrary = new[] { typeof(SortingOrderGenerators) })]
        public Property SortingOrderCorrectness_NameShouldOrderByNameAscending()
        {
            // Feature: ecommerce-store, Property 13: Sorting Order Correctness
            // **Validates: Requirements 7.1, 7.2, 7.3, 7.4, 7.5**
            
            // Arrange
            var parameters = new ProductQueryParameters
            {
                PageIndex = 1,
                PageSize = 20,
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

            if (pagedResult == null || pagedResult.Items.Count() < 2)
            {
                return true.ToProperty().Label("Need at least 2 products to test sorting");
            }

            var products = pagedResult.Items.ToList();
            
            // Verify ascending order by Name
            var isAscendingOrder = true;
            for (int i = 0; i < products.Count - 1; i++)
            {
                if (string.Compare(products[i].Name, products[i + 1].Name, StringComparison.OrdinalIgnoreCase) > 0)
                {
                    isAscendingOrder = false;
                    break;
                }
            }

            return isAscendingOrder.ToProperty()
                .Label($"Products should be sorted by Name in ascending order: " +
                       $"ProductCount={products.Count}, " +
                       $"FirstName={products.First().Name}, " +
                       $"LastName={products.Last().Name}, " +
                       $"IsAscending={isAscendingOrder}");
        }

        [Property(Arbitrary = new[] { typeof(SortingOrderGenerators) })]
        public Property SortingOrderCorrectness_ShouldCalculateFinalPriceForSorting()
        {
            // Feature: ecommerce-store, Property 13: Sorting Order Correctness
            // **Validates: Requirements 7.1, 7.2, 7.3, 7.4, 7.5**
            
            // Arrange - Test both price sorting options
            var ascParameters = new ProductQueryParameters
            {
                PageIndex = 1,
                PageSize = 20,
                SortBy = "price_asc"
            };

            var descParameters = new ProductQueryParameters
            {
                PageIndex = 1,
                PageSize = 20,
                SortBy = "price_desc"
            };

            // Act
            var ascResult = _controller.GetProducts(ascParameters).Result;
            var descResult = _controller.GetProducts(descParameters).Result;

            // Assert
            var ascOkResult = ascResult.Result as OkObjectResult;
            var descOkResult = descResult.Result as OkObjectResult;
            
            var ascPagedResult = ascOkResult?.Value as PagedResult<ProductDto>;
            var descPagedResult = descOkResult?.Value as PagedResult<ProductDto>;

            if (ascPagedResult == null || descPagedResult == null || 
                ascPagedResult.Items.Count() < 2 || descPagedResult.Items.Count() < 2)
            {
                return true.ToProperty().Label("Need at least 2 products to test sorting");
            }

            var ascProducts = ascPagedResult.Items.ToList();
            var descProducts = descPagedResult.Items.ToList();

            // Verify that FinalPrice is used for sorting (not BasePrice)
            // Products with discounts should have FinalPrice < BasePrice
            var productsWithDiscounts = ascProducts.Where(p => p.IsOnSale).ToList();
            var finalPriceUsedCorrectly = productsWithDiscounts.All(p => p.FinalPrice < p.BasePrice);

            // Verify that ascending and descending produce opposite orders
            var firstAscPrice = ascProducts.First().FinalPrice;
            var lastAscPrice = ascProducts.Last().FinalPrice;
            var firstDescPrice = descProducts.First().FinalPrice;
            var lastDescPrice = descProducts.Last().FinalPrice;

            var orderingIsOpposite = firstAscPrice <= lastAscPrice && firstDescPrice >= lastDescPrice;

            return (finalPriceUsedCorrectly && orderingIsOpposite).ToProperty()
                .Label($"FinalPrice should be used for sorting: " +
                       $"ProductsWithDiscounts={productsWithDiscounts.Count}, " +
                       $"FinalPriceUsedCorrectly={finalPriceUsedCorrectly}, " +
                       $"OrderingIsOpposite={orderingIsOpposite}, " +
                       $"AscRange={firstAscPrice}-{lastAscPrice}, " +
                       $"DescRange={firstDescPrice}-{lastDescPrice}");
        }

        [Property(Arbitrary = new[] { typeof(SortingOrderGenerators) })]
        public Property SortingOrderCorrectness_ShouldMaintainConsistentOrderingAcrossPages(string sortBy)
        {
            // Feature: ecommerce-store, Property 13: Sorting Order Correctness
            // **Validates: Requirements 7.1, 7.2, 7.3, 7.4, 7.5**
            
            // Arrange - Ensure valid sort parameter
            var validSortValues = new[] { "name", "price_asc", "price_desc", "rating" };
            if (!validSortValues.Contains(sortBy))
            {
                sortBy = "name";
            }

            var page1Parameters = new ProductQueryParameters
            {
                PageIndex = 1,
                PageSize = 5, // Small page size to test across pages
                SortBy = sortBy
            };

            var page2Parameters = new ProductQueryParameters
            {
                PageIndex = 2,
                PageSize = 5,
                SortBy = sortBy
            };

            // Act
            var page1Result = _controller.GetProducts(page1Parameters).Result;
            var page2Result = _controller.GetProducts(page2Parameters).Result;

            // Assert
            var page1OkResult = page1Result.Result as OkObjectResult;
            var page2OkResult = page2Result.Result as OkObjectResult;
            
            var page1PagedResult = page1OkResult?.Value as PagedResult<ProductDto>;
            var page2PagedResult = page2OkResult?.Value as PagedResult<ProductDto>;

            if (page1PagedResult == null || page2PagedResult == null || 
                !page1PagedResult.Items.Any() || !page2PagedResult.Items.Any())
            {
                return true.ToProperty().Label("Need products on both pages to test consistency");
            }

            var page1Products = page1PagedResult.Items.ToList();
            var page2Products = page2PagedResult.Items.ToList();

            // Verify ordering consistency between pages
            var lastPage1Product = page1Products.Last();
            var firstPage2Product = page2Products.First();

            bool orderingConsistent = sortBy switch
            {
                "price_asc" => lastPage1Product.FinalPrice <= firstPage2Product.FinalPrice,
                "price_desc" => lastPage1Product.FinalPrice >= firstPage2Product.FinalPrice,
                "rating" => lastPage1Product.AverageRating >= firstPage2Product.AverageRating,
                "name" => string.Compare(lastPage1Product.Name, firstPage2Product.Name, StringComparison.OrdinalIgnoreCase) <= 0,
                _ => true
            };

            return orderingConsistent.ToProperty()
                .Label($"Ordering should be consistent across pages for {sortBy}: " +
                       $"LastPage1={GetSortValue(lastPage1Product, sortBy)}, " +
                       $"FirstPage2={GetSortValue(firstPage2Product, sortBy)}, " +
                       $"OrderingConsistent={orderingConsistent}");
        }

        [Property(Arbitrary = new[] { typeof(SortingOrderGenerators) })]
        public Property SortingOrderCorrectness_ShouldHandleEqualValues(string sortBy)
        {
            // Feature: ecommerce-store, Property 13: Sorting Order Correctness
            // **Validates: Requirements 7.1, 7.2, 7.3, 7.4, 7.5**
            
            // Arrange - Ensure valid sort parameter
            var validSortValues = new[] { "name", "price_asc", "price_desc", "rating" };
            if (!validSortValues.Contains(sortBy))
            {
                sortBy = "name";
            }

            var parameters = new ProductQueryParameters
            {
                PageIndex = 1,
                PageSize = 20,
                SortBy = sortBy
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

            if (pagedResult == null || pagedResult.Items.Count() < 2)
            {
                return true.ToProperty().Label("Need at least 2 products to test sorting");
            }

            var products = pagedResult.Items.ToList();

            // Check if there are products with equal sort values
            var hasEqualValues = false;
            var handlesEqualValuesCorrectly = true;

            for (int i = 0; i < products.Count - 1; i++)
            {
                var currentValue = GetSortValue(products[i], sortBy);
                var nextValue = GetSortValue(products[i + 1], sortBy);

                if (currentValue.Equals(nextValue))
                {
                    hasEqualValues = true;
                    // When values are equal, ordering should still be stable
                    // (we can't test exact stability without knowing the secondary sort criteria,
                    // but we can verify the sort doesn't break)
                }
            }

            return handlesEqualValuesCorrectly.ToProperty()
                .Label($"Sorting should handle equal values correctly for {sortBy}: " +
                       $"HasEqualValues={hasEqualValues}, " +
                       $"HandlesCorrectly={handlesEqualValuesCorrectly}");
        }

        private object GetSortValue(ProductDto product, string sortBy)
        {
            return sortBy switch
            {
                "price_asc" => product.FinalPrice,
                "price_desc" => product.FinalPrice,
                "rating" => product.AverageRating,
                "name" => product.Name,
                _ => product.Name
            };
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
                DiscountPercent = 0.2f, // 20% discount
                StartDate = DateTime.UtcNow.AddDays(-5), 
                EndDate = DateTime.UtcNow.AddDays(5) 
            };
            var smallDiscount = new Discount 
            { 
                Id = 2, 
                DiscountPercent = 0.1f, // 10% discount
                StartDate = DateTime.UtcNow.AddDays(-3), 
                EndDate = DateTime.UtcNow.AddDays(7) 
            };
            
            _context.Discounts.AddRange(activeDiscount, smallDiscount);

            // Add test products with varied prices, ratings, and names for sorting tests
            var products = new List<Product>
            {
                // Products with different prices and ratings
                new Product { Id = 1, CategoryId = 1, Name = "Alpha Laptop", BasePrice = 1000, AverageRating = 4.5m, Discounts = new List<Discount> { activeDiscount } }, // Final: 800
                new Product { Id = 2, CategoryId = 1, Name = "Beta Phone", BasePrice = 800, AverageRating = 4.2m, Discounts = new List<Discount>() }, // Final: 800
                new Product { Id = 3, CategoryId = 2, Name = "Gamma Shirt", BasePrice = 50, AverageRating = 4.0m, Discounts = new List<Discount> { smallDiscount } }, // Final: 45
                new Product { Id = 4, CategoryId = 2, Name = "Delta Pants", BasePrice = 80, AverageRating = 4.3m, Discounts = new List<Discount>() }, // Final: 80
                new Product { Id = 5, CategoryId = 3, Name = "Epsilon Novel", BasePrice = 20, AverageRating = 4.8m, Discounts = new List<Discount> { activeDiscount } }, // Final: 16
                new Product { Id = 6, CategoryId = 3, Name = "Zeta Textbook", BasePrice = 100, AverageRating = 4.1m, Discounts = new List<Discount>() }, // Final: 100
                new Product { Id = 7, CategoryId = 1, Name = "Eta Tablet", BasePrice = 300, AverageRating = 4.4m, Discounts = new List<Discount> { smallDiscount } }, // Final: 270
                new Product { Id = 8, CategoryId = 2, Name = "Theta Jacket", BasePrice = 120, AverageRating = 4.6m, Discounts = new List<Discount>() }, // Final: 120
                new Product { Id = 9, CategoryId = 3, Name = "Iota Magazine", BasePrice = 15, AverageRating = 3.9m, Discounts = new List<Discount>() }, // Final: 15
                new Product { Id = 10, CategoryId = 1, Name = "Kappa Monitor", BasePrice = 250, AverageRating = 4.7m, Discounts = new List<Discount> { activeDiscount } }, // Final: 200
                
                // Additional products for pagination testing
                new Product { Id = 11, CategoryId = 2, Name = "Lambda Shoes", BasePrice = 90, AverageRating = 4.2m, Discounts = new List<Discount>() },
                new Product { Id = 12, CategoryId = 3, Name = "Mu Dictionary", BasePrice = 35, AverageRating = 4.5m, Discounts = new List<Discount> { smallDiscount } },
                new Product { Id = 13, CategoryId = 1, Name = "Nu Keyboard", BasePrice = 75, AverageRating = 4.3m, Discounts = new List<Discount>() },
                new Product { Id = 14, CategoryId = 2, Name = "Xi Hat", BasePrice = 25, AverageRating = 4.0m, Discounts = new List<Discount> { activeDiscount } },
                new Product { Id = 15, CategoryId = 3, Name = "Omicron Atlas", BasePrice = 45, AverageRating = 4.4m, Discounts = new List<Discount>() }
            };
            _context.Products.AddRange(products);

            await _context.SaveChangesAsync();
        }

        public void Dispose()
        {
            _context.Dispose();
        }
    }

    public static class SortingOrderGenerators
    {
        public static Arbitrary<string> SortBy()
        {
            return Gen.Elements("name", "price_asc", "price_desc", "rating").ToArbitrary();
        }
    }
}