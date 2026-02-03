using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;
using GymAPI.Data;
using GymAPI.DTOs;
using GymAPI.Models;

namespace GymAPI.Tests.IntegrationTests
{
    public class EcommerceIntegrationTests : IClassFixture<WebApplicationFactory<Program>>, IDisposable
    {
        private readonly WebApplicationFactory<Program> _factory;
        private readonly HttpClient _client;

        public EcommerceIntegrationTests(WebApplicationFactory<Program> factory)
        {
            _factory = factory.WithWebHostBuilder(builder =>
            {
                builder.ConfigureServices(services =>
                {
                    // Remove the existing DbContext registration
                    var descriptor = services.SingleOrDefault(
                        d => d.ServiceType == typeof(DbContextOptions<GymDbContext>));
                    if (descriptor != null)
                    {
                        services.Remove(descriptor);
                    }

                    // Add in-memory database for testing
                    services.AddDbContext<GymDbContext>(options =>
                    {
                        options.UseInMemoryDatabase("IntegrationTestDatabase");
                    });
                });
            });

            _client = _factory.CreateClient();
            
            // Seed test data once
            SeedTestDataOnce();
        }

        private void SeedTestDataOnce()
        {
            using var scope = _factory.Services.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<GymDbContext>();
            
            // Only seed if not already seeded
            if (!context.Products.Any())
            {
                SeedTestDataSync(context);
            }
        }

        private void SeedTestDataSync(GymDbContext context)
        {
            // Add test categories
            var categories = new List<Category>
            {
                new Category { Id = 1, Name = "Electronics", Slug = "electronics", IsActive = true },
                new Category { Id = 2, Name = "Clothing", Slug = "clothing", IsActive = true },
                new Category { Id = 3, Name = "Books", Slug = "books", IsActive = true }
            };
            context.Categories.AddRange(categories);

            // Add test discounts
            var activeDiscount = new Discount 
            { 
                Id = 1, 
                DiscountPercent = 0.2f, 
                StartDate = DateTime.UtcNow.AddDays(-5), 
                EndDate = DateTime.UtcNow.AddDays(5) 
            };
            var smallDiscount = new Discount 
            { 
                Id = 2, 
                DiscountPercent = 0.1f, 
                StartDate = DateTime.UtcNow.AddDays(-3), 
                EndDate = DateTime.UtcNow.AddDays(7) 
            };
            
            context.Discounts.AddRange(activeDiscount, smallDiscount);

            // Add test products
            var products = new List<Product>
            {
                // Electronics with discounts
                new Product 
                { 
                    Id = 1, 
                    CategoryId = 1, 
                    Name = "Gaming Laptop", 
                    Description = "High-performance gaming laptop",
                    Content = "Detailed specs...",
                    BasePrice = 1500, 
                    ImageUrl = "laptop.jpg",
                    AverageRating = 4.5m, 
                    Discounts = new List<Discount> { activeDiscount }
                },
                new Product 
                { 
                    Id = 2, 
                    CategoryId = 1, 
                    Name = "Smartphone", 
                    Description = "Latest smartphone",
                    Content = "Advanced features...",
                    BasePrice = 800, 
                    ImageUrl = "phone.jpg",
                    AverageRating = 4.2m, 
                    Discounts = new List<Discount> { smallDiscount }
                },
                new Product 
                { 
                    Id = 3, 
                    CategoryId = 1, 
                    Name = "Tablet", 
                    Description = "Portable tablet",
                    Content = "Perfect for work...",
                    BasePrice = 400, 
                    ImageUrl = "tablet.jpg",
                    AverageRating = 4.0m, 
                    Discounts = new List<Discount>()
                },

                // Clothing
                new Product 
                { 
                    Id = 4, 
                    CategoryId = 2, 
                    Name = "Cotton T-Shirt", 
                    Description = "Comfortable cotton t-shirt",
                    Content = "100% cotton...",
                    BasePrice = 25, 
                    ImageUrl = "tshirt.jpg",
                    AverageRating = 4.3m, 
                    Discounts = new List<Discount> { activeDiscount }
                },
                new Product 
                { 
                    Id = 5, 
                    CategoryId = 2, 
                    Name = "Jeans", 
                    Description = "Classic blue jeans",
                    Content = "Durable denim...",
                    BasePrice = 60, 
                    ImageUrl = "jeans.jpg",
                    AverageRating = 4.1m, 
                    Discounts = new List<Discount>()
                },

                // Books
                new Product 
                { 
                    Id = 6, 
                    CategoryId = 3, 
                    Name = "Programming Guide", 
                    Description = "Complete programming guide",
                    Content = "Learn programming...",
                    BasePrice = 45, 
                    ImageUrl = "book.jpg",
                    AverageRating = 4.7m, 
                    Discounts = new List<Discount> { smallDiscount }
                },
                new Product 
                { 
                    Id = 7, 
                    CategoryId = 3, 
                    Name = "Fiction Novel", 
                    Description = "Bestselling fiction",
                    Content = "Engaging story...",
                    BasePrice = 20, 
                    ImageUrl = "novel.jpg",
                    AverageRating = 4.4m, 
                    Discounts = new List<Discount>()
                }
            };
            context.Products.AddRange(products);

            // Add product variants
            var variants = new List<ProductVariant>
            {
                new ProductVariant { Id = 1, ProductId = 1, Size = "15-inch", Color = "Black", PriceModifier = 0, StockQuantity = 10 },
                new ProductVariant { Id = 2, ProductId = 1, Size = "17-inch", Color = "Silver", PriceModifier = 200, StockQuantity = 5 },
                new ProductVariant { Id = 3, ProductId = 4, Size = "M", Color = "Blue", PriceModifier = 0, StockQuantity = 50 },
                new ProductVariant { Id = 4, ProductId = 4, Size = "L", Color = "Red", PriceModifier = 0, StockQuantity = 30 },
                new ProductVariant { Id = 5, ProductId = 5, Size = "32", Color = "Blue", PriceModifier = 0, StockQuantity = 25 },
                new ProductVariant { Id = 6, ProductId = 5, Size = "34", Color = "Black", PriceModifier = 5, StockQuantity = 20 }
            };
            context.ProductVariants.AddRange(variants);

            context.SaveChanges();
        }

        [Fact]
        public async Task GetProducts_ShouldReturnPagedResults()
        {
            // Act
            var response = await _client.GetAsync("/api/products?pageIndex=1&pageSize=5");

            // Assert
            response.EnsureSuccessStatusCode();
            var content = await response.Content.ReadAsStringAsync();
            var result = JsonSerializer.Deserialize<PagedResult<ProductDto>>(content, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            Assert.NotNull(result);
            Assert.True(result.Items.Any());
            Assert.Equal(1, result.PageIndex);
            Assert.Equal(5, result.PageSize);
            Assert.True(result.TotalCount > 0);
            Assert.True(result.TotalPages > 0);
        }

        [Fact]
        public async Task GetProducts_WithCategoryFilter_ShouldReturnFilteredResults()
        {
            // Act
            var response = await _client.GetAsync("/api/products?categoryId=1&pageSize=10");

            // Assert
            response.EnsureSuccessStatusCode();
            var content = await response.Content.ReadAsStringAsync();
            var result = JsonSerializer.Deserialize<PagedResult<ProductDto>>(content, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            Assert.NotNull(result);
            Assert.All(result.Items, product => 
            {
                Assert.NotNull(product.Category);
                Assert.Equal(1, product.Category.Id);
            });
        }

        [Fact]
        public async Task GetProducts_WithDiscountFilter_ShouldReturnOnlyDiscountedProducts()
        {
            // Act
            var response = await _client.GetAsync("/api/products?hasDiscount=true&pageSize=10");

            // Assert
            response.EnsureSuccessStatusCode();
            var content = await response.Content.ReadAsStringAsync();
            var result = JsonSerializer.Deserialize<PagedResult<ProductDto>>(content, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            Assert.NotNull(result);
            Assert.All(result.Items, product => 
            {
                Assert.True(product.IsOnSale);
                Assert.NotNull(product.ActiveDiscount);
                Assert.True(product.FinalPrice < product.BasePrice);
            });
        }

        [Fact]
        public async Task GetProducts_WithPriceAscendingSort_ShouldReturnSortedResults()
        {
            // Act
            var response = await _client.GetAsync("/api/products?sortBy=price_asc&pageSize=10");

            // Assert
            response.EnsureSuccessStatusCode();
            var content = await response.Content.ReadAsStringAsync();
            var result = JsonSerializer.Deserialize<PagedResult<ProductDto>>(content, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            Assert.NotNull(result);
            var products = result.Items.ToList();
            
            for (int i = 0; i < products.Count - 1; i++)
            {
                Assert.True(products[i].FinalPrice <= products[i + 1].FinalPrice);
            }
        }

        [Fact]
        public async Task GetProducts_WithPriceDescendingSort_ShouldReturnSortedResults()
        {
            // Act
            var response = await _client.GetAsync("/api/products?sortBy=price_desc&pageSize=10");

            // Assert
            response.EnsureSuccessStatusCode();
            var content = await response.Content.ReadAsStringAsync();
            var result = JsonSerializer.Deserialize<PagedResult<ProductDto>>(content, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            Assert.NotNull(result);
            var products = result.Items.ToList();
            
            for (int i = 0; i < products.Count - 1; i++)
            {
                Assert.True(products[i].FinalPrice >= products[i + 1].FinalPrice);
            }
        }

        [Fact]
        public async Task GetProducts_WithRatingSort_ShouldReturnSortedResults()
        {
            // Act
            var response = await _client.GetAsync("/api/products?sortBy=rating&pageSize=10");

            // Assert
            response.EnsureSuccessStatusCode();
            var content = await response.Content.ReadAsStringAsync();
            var result = JsonSerializer.Deserialize<PagedResult<ProductDto>>(content, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            Assert.NotNull(result);
            var products = result.Items.ToList();
            
            for (int i = 0; i < products.Count - 1; i++)
            {
                Assert.True(products[i].AverageRating >= products[i + 1].AverageRating);
            }
        }

        [Fact]
        public async Task GetProducts_WithCombinedFiltersAndSorting_ShouldWork()
        {
            // Act
            var response = await _client.GetAsync("/api/products?categoryId=1&hasDiscount=true&sortBy=price_asc&pageSize=5");

            // Assert
            response.EnsureSuccessStatusCode();
            var content = await response.Content.ReadAsStringAsync();
            var result = JsonSerializer.Deserialize<PagedResult<ProductDto>>(content, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            Assert.NotNull(result);
            
            // Verify filtering
            Assert.All(result.Items, product => 
            {
                Assert.NotNull(product.Category);
                Assert.Equal(1, product.Category.Id);
                Assert.True(product.IsOnSale);
            });

            // Verify sorting
            var products = result.Items.ToList();
            for (int i = 0; i < products.Count - 1; i++)
            {
                Assert.True(products[i].FinalPrice <= products[i + 1].FinalPrice);
            }
        }

        [Fact]
        public async Task GetProducts_WithPagination_ShouldReturnCorrectPages()
        {
            // Act - Get first page
            var page1Response = await _client.GetAsync("/api/products?pageIndex=1&pageSize=3&sortBy=name");
            var page2Response = await _client.GetAsync("/api/products?pageIndex=2&pageSize=3&sortBy=name");

            // Assert
            page1Response.EnsureSuccessStatusCode();
            page2Response.EnsureSuccessStatusCode();

            var page1Content = await page1Response.Content.ReadAsStringAsync();
            var page2Content = await page2Response.Content.ReadAsStringAsync();

            var page1Result = JsonSerializer.Deserialize<PagedResult<ProductDto>>(page1Content, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });
            var page2Result = JsonSerializer.Deserialize<PagedResult<ProductDto>>(page2Content, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            Assert.NotNull(page1Result);
            Assert.NotNull(page2Result);

            // Verify pagination metadata
            Assert.Equal(1, page1Result.PageIndex);
            Assert.Equal(2, page2Result.PageIndex);
            Assert.Equal(3, page1Result.PageSize);
            Assert.Equal(3, page2Result.PageSize);
            Assert.Equal(page1Result.TotalCount, page2Result.TotalCount);

            // Verify no overlap between pages
            var page1Ids = page1Result.Items.Select(p => p.Id).ToHashSet();
            var page2Ids = page2Result.Items.Select(p => p.Id).ToHashSet();
            Assert.Empty(page1Ids.Intersect(page2Ids));
        }

        [Fact]
        public async Task GetProductById_WithValidId_ShouldReturnProduct()
        {
            // Act - Use a known product ID from seeded data
            var response = await _client.GetAsync("/api/products/1");

            // Assert
            response.EnsureSuccessStatusCode();
            var content = await response.Content.ReadAsStringAsync();
            var result = JsonSerializer.Deserialize<ProductDto>(content, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            Assert.NotNull(result);
            Assert.Equal(1, result.Id);
            Assert.Equal("Gaming Laptop", result.Name);
            Assert.NotNull(result.Category);
            Assert.NotNull(result.Variants);
        }

        [Fact]
        public async Task GetProductById_WithInvalidId_ShouldReturnNotFound()
        {
            // Act
            var response = await _client.GetAsync("/api/products/99999");

            // Assert
            Assert.Equal(System.Net.HttpStatusCode.NotFound, response.StatusCode);
        }

        [Fact]
        public async Task GetProductsByCategory_WithValidCategoryId_ShouldReturnProducts()
        {
            // Act - Use a known category ID from seeded data
            var response = await _client.GetAsync("/api/products/category/1");

            // Assert
            response.EnsureSuccessStatusCode();
            var content = await response.Content.ReadAsStringAsync();
            var result = JsonSerializer.Deserialize<List<ProductDto>>(content, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            Assert.NotNull(result);
            Assert.All(result, product => 
            {
                Assert.NotNull(product.Category);
                Assert.Equal(1, product.Category.Id);
            });
        }

        [Fact]
        public async Task GetProducts_WithInvalidParameters_ShouldReturnBadRequest()
        {
            // Test invalid page index
            var response1 = await _client.GetAsync("/api/products?pageIndex=0");
            Assert.Equal(System.Net.HttpStatusCode.BadRequest, response1.StatusCode);

            // Test invalid page size
            var response2 = await _client.GetAsync("/api/products?pageSize=0");
            Assert.Equal(System.Net.HttpStatusCode.BadRequest, response2.StatusCode);

            // Test excessive page size
            var response3 = await _client.GetAsync("/api/products?pageSize=101");
            Assert.Equal(System.Net.HttpStatusCode.BadRequest, response3.StatusCode);

            // Test invalid sort parameter
            var response4 = await _client.GetAsync("/api/products?sortBy=invalid");
            Assert.Equal(System.Net.HttpStatusCode.BadRequest, response4.StatusCode);

            // Test invalid category ID
            var response5 = await _client.GetAsync("/api/products?categoryId=0");
            Assert.Equal(System.Net.HttpStatusCode.BadRequest, response5.StatusCode);
        }

        [Fact]
        public async Task GetProducts_ComplexScenario_ShouldWorkCorrectly()
        {
            // Test a complex scenario with multiple filters, sorting, and pagination
            
            // Act - Get electronics products with discounts, sorted by price descending, page 1
            var response = await _client.GetAsync("/api/products?categoryId=1&hasDiscount=true&sortBy=price_desc&pageIndex=1&pageSize=5");

            // Assert
            response.EnsureSuccessStatusCode();
            var content = await response.Content.ReadAsStringAsync();
            var result = JsonSerializer.Deserialize<PagedResult<ProductDto>>(content, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            Assert.NotNull(result);

            // Verify all products meet the criteria
            Assert.All(result.Items, product => 
            {
                // Category filter
                Assert.NotNull(product.Category);
                Assert.Equal(1, product.Category.Id);
                Assert.Equal("Electronics", product.Category.Name);

                // Discount filter
                Assert.True(product.IsOnSale);
                Assert.NotNull(product.ActiveDiscount);
                Assert.True(product.FinalPrice < product.BasePrice);

                // Relationship inclusion
                Assert.NotNull(product.Variants);
            });

            // Verify sorting (price descending)
            var products = result.Items.ToList();
            for (int i = 0; i < products.Count - 1; i++)
            {
                Assert.True(products[i].FinalPrice >= products[i + 1].FinalPrice);
            }

            // Verify pagination metadata
            Assert.Equal(1, result.PageIndex);
            Assert.Equal(5, result.PageSize);
            Assert.True(result.TotalCount >= 0);
            Assert.True(result.TotalPages >= 0);
        }

        [Fact]
        public async Task GetProducts_EmptyResults_ShouldHandleGracefully()
        {
            // Act - Request products from a non-existent category
            var response = await _client.GetAsync("/api/products?categoryId=999&pageSize=10");

            // Assert
            response.EnsureSuccessStatusCode();
            var content = await response.Content.ReadAsStringAsync();
            var result = JsonSerializer.Deserialize<PagedResult<ProductDto>>(content, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            Assert.NotNull(result);
            Assert.Empty(result.Items);
            Assert.Equal(0, result.TotalCount);
            Assert.Equal(0, result.TotalPages);
            Assert.False(result.HasPreviousPage);
            Assert.False(result.HasNextPage);
        }

        public void Dispose()
        {
            _client.Dispose();
        }
    }
}