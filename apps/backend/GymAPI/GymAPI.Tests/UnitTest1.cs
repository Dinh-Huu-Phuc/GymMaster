using FsCheck;
using FsCheck.Xunit;
using GymAPI.Models;
using System.Reflection;

namespace GymAPI.Tests;

public class SimpleTest
{
    [Fact]
    public void SimpleTestMethod()
    {
        Assert.True(true);
    }
}

/// <summary>
/// **Feature: ecommerce-store, Property 1: Entity Structure Completeness**
/// Property-based tests for verifying entity structure completeness.
/// **Validates: Requirements 1.1, 1.2, 1.3, 1.4, 1.5**
/// </summary>
public class EntityStructureCompletenessTests
{
    /// <summary>
    /// Property test for Category entity structure completeness.
    /// Verifies all required fields are present and accessible with correct data types.
    /// </summary>
    [Property(MaxTest = 100)]
    public void CategoryEntityStructureCompleteness(int id, string name, string slug, bool isActive)
    {
        // Arrange: Create a Category instance
        var category = new Category
        {
            Id = id,
            Name = name ?? string.Empty,
            Slug = slug ?? string.Empty,
            IsActive = isActive
        };

        // Act & Assert: Verify all required properties exist and are accessible
        var categoryType = typeof(Category);
        
        // Check Id property
        var idProperty = categoryType.GetProperty("Id");
        var idAccessible = idProperty != null && 
                          idProperty.PropertyType == typeof(int) && 
                          idProperty.CanRead && 
                          idProperty.CanWrite;
        
        // Check Name property
        var nameProperty = categoryType.GetProperty("Name");
        var nameAccessible = nameProperty != null && 
                            nameProperty.PropertyType == typeof(string) && 
                            nameProperty.CanRead && 
                            nameProperty.CanWrite;
        
        // Check Slug property
        var slugProperty = categoryType.GetProperty("Slug");
        var slugAccessible = slugProperty != null && 
                            slugProperty.PropertyType == typeof(string) && 
                            slugProperty.CanRead && 
                            slugProperty.CanWrite;
        
        // Check IsActive property
        var isActiveProperty = categoryType.GetProperty("IsActive");
        var isActiveAccessible = isActiveProperty != null && 
                                isActiveProperty.PropertyType == typeof(bool) && 
                                isActiveProperty.CanRead && 
                                isActiveProperty.CanWrite;
        
        // Check Products navigation property
        var productsProperty = categoryType.GetProperty("Products");
        var productsAccessible = productsProperty != null && 
                                typeof(ICollection<Product>).IsAssignableFrom(productsProperty.PropertyType) && 
                                productsProperty.CanRead && 
                                productsProperty.CanWrite;

        // Verify property values can be set and retrieved correctly
        var idValue = (int)idProperty!.GetValue(category)!;
        var nameValue = (string)nameProperty!.GetValue(category)!;
        var slugValue = (string)slugProperty!.GetValue(category)!;
        var isActiveValue = (bool)isActiveProperty!.GetValue(category)!;
        var productsValue = productsProperty!.GetValue(category);

        Assert.True(idAccessible && nameAccessible && slugAccessible && isActiveAccessible && productsAccessible &&
               idValue == category.Id &&
               nameValue == category.Name &&
               slugValue == category.Slug &&
               isActiveValue == category.IsActive &&
               productsValue != null);
    }

    /// <summary>
    /// Property test for Product entity structure completeness.
    /// Verifies all required fields are present and accessible with correct data types.
    /// </summary>
    [Property(MaxTest = 100)]
    public void ProductEntityStructureCompleteness(int id, int categoryId, string name, string description, string content, decimal basePrice, string imageUrl, decimal averageRating)
    {
        // Arrange: Create a Product instance with proper null handling
        var product = new Product
        {
            Id = id,
            CategoryId = categoryId,
            Name = name ?? string.Empty,
            Description = description ?? string.Empty,
            Content = content ?? string.Empty,
            BasePrice = Math.Abs(basePrice), // Ensure positive price
            ImageUrl = imageUrl ?? string.Empty,
            AverageRating = Math.Max(0, Math.Min(5, Math.Abs(averageRating))) // Clamp to 0-5 range
        };

        // Act & Assert: Verify all required properties exist and are accessible
        var productType = typeof(Product);
        
        var properties = new[]
        {
            (Name: "Id", Type: typeof(int), Value: (object)product.Id),
            (Name: "CategoryId", Type: typeof(int), Value: (object)product.CategoryId),
            (Name: "Name", Type: typeof(string), Value: (object)product.Name),
            (Name: "Description", Type: typeof(string), Value: (object)product.Description),
            (Name: "Content", Type: typeof(string), Value: (object)product.Content),
            (Name: "BasePrice", Type: typeof(decimal), Value: (object)product.BasePrice),
            (Name: "ImageUrl", Type: typeof(string), Value: (object)product.ImageUrl),
            (Name: "AverageRating", Type: typeof(decimal), Value: (object)product.AverageRating)
        };

        var navigationProperties = new[]
        {
            (Name: "Category", Type: typeof(Category)),
            (Name: "Variants", Type: typeof(ICollection<ProductVariant>)),
            (Name: "Reviews", Type: typeof(ICollection<Review>)),
            (Name: "Discounts", Type: typeof(ICollection<Discount>))
        };

        // Check all scalar properties
        var scalarPropertiesValid = properties.All(prop =>
        {
            var property = productType.GetProperty(prop.Name);
            if (property == null || property.PropertyType != prop.Type || !property.CanRead || !property.CanWrite)
                return false;
            
            var actualValue = property.GetValue(product);
            return Equals(actualValue, prop.Value);
        });

        // Check all navigation properties
        var navigationPropertiesValid = navigationProperties.All(prop =>
        {
            var property = productType.GetProperty(prop.Name);
            if (property == null || !prop.Type.IsAssignableFrom(property.PropertyType) || !property.CanRead || !property.CanWrite)
                return false;
            
            var value = property.GetValue(product);
            // For collection properties, they should be initialized (not null)
            // For reference properties like Category, they can be null initially
            if (prop.Name == "Category")
            {
                // Category can be null initially, just check that the property exists and is accessible
                return true;
            }
            else
            {
                // Collection properties should be initialized
                return value != null;
            }
        });

        Assert.True(scalarPropertiesValid && navigationPropertiesValid);
    }

    /// <summary>
    /// Property test for Discount entity structure completeness.
    /// Verifies all required fields are present and accessible with correct data types.
    /// </summary>
    [Property(MaxTest = 100)]
    public void DiscountEntityStructureCompleteness(int id, float discountPercent, DateTime startDate, DateTime endDate)
    {
        // Arrange: Ensure valid discount percent and date range
        var validDiscountPercent = Math.Max(0, Math.Min(1, Math.Abs(discountPercent)));
        var validStartDate = startDate;
        var validEndDate = endDate > startDate ? endDate : startDate.AddDays(1);

        var discount = new Discount
        {
            Id = id,
            DiscountPercent = validDiscountPercent,
            StartDate = validStartDate,
            EndDate = validEndDate
        };

        // Act & Assert: Verify all required properties exist and are accessible
        var discountType = typeof(Discount);
        
        var properties = new[]
        {
            (Name: "Id", Type: typeof(int), Value: (object)discount.Id),
            (Name: "DiscountPercent", Type: typeof(float), Value: (object)discount.DiscountPercent),
            (Name: "StartDate", Type: typeof(DateTime), Value: (object)discount.StartDate),
            (Name: "EndDate", Type: typeof(DateTime), Value: (object)discount.EndDate)
        };

        // Check Products navigation property
        var productsProperty = discountType.GetProperty("Products");
        var productsAccessible = productsProperty != null &&
                                typeof(ICollection<Product>).IsAssignableFrom(productsProperty.PropertyType) &&
                                productsProperty.CanRead &&
                                productsProperty.CanWrite &&
                                productsProperty.GetValue(discount) != null;

        // Check all scalar properties
        var scalarPropertiesValid = properties.All(prop =>
        {
            var property = discountType.GetProperty(prop.Name);
            return property != null &&
                   property.PropertyType == prop.Type &&
                   property.CanRead &&
                   property.CanWrite &&
                   Equals(property.GetValue(discount), prop.Value);
        });

        Assert.True(scalarPropertiesValid && productsAccessible);
    }

    /// <summary>
    /// Property test for ProductVariant entity structure completeness.
    /// Verifies all required fields are present and accessible with correct data types.
    /// </summary>
    [Property(MaxTest = 100)]
    public void ProductVariantEntityStructureCompleteness(int id, int productId, string size, string color, decimal priceModifier, int stockQuantity)
    {
        // Arrange: Create a ProductVariant instance
        var variant = new ProductVariant
        {
            Id = id,
            ProductId = productId,
            Size = size ?? string.Empty,
            Color = color ?? string.Empty,
            PriceModifier = priceModifier,
            StockQuantity = Math.Max(0, stockQuantity) // Ensure non-negative stock
        };

        // Act & Assert: Verify all required properties exist and are accessible
        var variantType = typeof(ProductVariant);
        
        var properties = new[]
        {
            (Name: "Id", Type: typeof(int), Value: (object)variant.Id),
            (Name: "ProductId", Type: typeof(int), Value: (object)variant.ProductId),
            (Name: "Size", Type: typeof(string), Value: (object)variant.Size),
            (Name: "Color", Type: typeof(string), Value: (object)variant.Color),
            (Name: "PriceModifier", Type: typeof(decimal), Value: (object)variant.PriceModifier),
            (Name: "StockQuantity", Type: typeof(int), Value: (object)variant.StockQuantity)
        };

        // Check Product navigation property
        var productProperty = variantType.GetProperty("Product");
        var productAccessible = productProperty != null &&
                               productProperty.PropertyType == typeof(Product) &&
                               productProperty.CanRead &&
                               productProperty.CanWrite;

        // Check all scalar properties
        var scalarPropertiesValid = properties.All(prop =>
        {
            var property = variantType.GetProperty(prop.Name);
            return property != null &&
                   property.PropertyType == prop.Type &&
                   property.CanRead &&
                   property.CanWrite &&
                   Equals(property.GetValue(variant), prop.Value);
        });

        Assert.True(scalarPropertiesValid && productAccessible);
    }

    /// <summary>
    /// Property test for Review entity structure completeness.
    /// Verifies all required fields are present and accessible with correct data types.
    /// </summary>
    [Property(MaxTest = 100)]
    public void ReviewEntityStructureCompleteness(int id, int userId, int productId, int rating, string comment)
    {
        // Arrange: Create a Review instance with valid rating
        var validRating = Math.Max(1, Math.Min(5, Math.Abs(rating))); // Clamp to 1-5 range
        
        var review = new Review
        {
            Id = id,
            UserId = userId,
            ProductId = productId,
            Rating = validRating,
            Comment = comment ?? string.Empty
        };

        // Act & Assert: Verify all required properties exist and are accessible
        var reviewType = typeof(Review);
        
        var properties = new[]
        {
            (Name: "Id", Type: typeof(int), Value: (object)review.Id),
            (Name: "UserId", Type: typeof(int), Value: (object)review.UserId),
            (Name: "ProductId", Type: typeof(int), Value: (object)review.ProductId),
            (Name: "Rating", Type: typeof(int), Value: (object)review.Rating),
            (Name: "Comment", Type: typeof(string), Value: (object)review.Comment)
        };

        // Check Product navigation property
        var productProperty = reviewType.GetProperty("Product");
        var productAccessible = productProperty != null &&
                               productProperty.PropertyType == typeof(Product) &&
                               productProperty.CanRead &&
                               productProperty.CanWrite;

        // Check all scalar properties
        var scalarPropertiesValid = properties.All(prop =>
        {
            var property = reviewType.GetProperty(prop.Name);
            return property != null &&
                   property.PropertyType == prop.Type &&
                   property.CanRead &&
                   property.CanWrite &&
                   Equals(property.GetValue(review), prop.Value);
        });

        Assert.True(scalarPropertiesValid && productAccessible);
    }

    /// <summary>
    /// Comprehensive property test that verifies all entity types have complete structure.
    /// This test ensures that all entities can be instantiated and their properties accessed correctly.
    /// </summary>
    [Property(MaxTest = 100)]
    public void AllEntitiesStructureCompleteness(int _)
    {
        // Test that all entity types can be instantiated
        var category = new Category();
        var product = new Product();
        var discount = new Discount();
        var variant = new ProductVariant();
        var review = new Review();

        // Verify all entities have the expected number of properties
        var categoryProperties = typeof(Category).GetProperties().Length;
        var productProperties = typeof(Product).GetProperties().Length;
        var discountProperties = typeof(Discount).GetProperties().Length;
        var variantProperties = typeof(ProductVariant).GetProperties().Length;
        var reviewProperties = typeof(Review).GetProperties().Length;

        // Expected property counts based on the entity definitions
        var expectedCategoryProperties = 4; // Id, Name, Slug, IsActive, Products
        var expectedProductProperties = 11; // Id, CategoryId, Name, Description, Content, BasePrice, ImageUrl, AverageRating, Category, Variants, Reviews, Discounts
        var expectedDiscountProperties = 5; // Id, DiscountPercent, StartDate, EndDate, Products
        var expectedVariantProperties = 7; // Id, ProductId, Size, Color, PriceModifier, StockQuantity, Product
        var expectedReviewProperties = 6; // Id, UserId, ProductId, Rating, Comment, Product

        Assert.True(categoryProperties >= expectedCategoryProperties &&
               productProperties >= expectedProductProperties &&
               discountProperties >= expectedDiscountProperties &&
               variantProperties >= expectedVariantProperties &&
               reviewProperties >= expectedReviewProperties &&
               category != null &&
               product != null &&
               discount != null &&
               variant != null &&
               review != null);
    }
}

/// <summary>
/// **Feature: ecommerce-store, Property 2: Foreign Key Relationship Integrity**
/// Property-based tests for verifying foreign key relationship integrity.
/// **Validates: Requirements 1.6**
/// </summary>
public class ForeignKeyRelationshipIntegrityTests
{
    /// <summary>
    /// Property test for Product-Category foreign key relationship integrity.
    /// Verifies that for any product with a category ID, the category should exist and be navigable through the relationship.
    /// </summary>
    [Property(MaxTest = 100)]
    public void ProductCategoryForeignKeyIntegrity(int productId, int categoryId, string productName, string categoryName)
    {
        // Arrange: Create a valid category and product with proper relationship
        var category = new Category
        {
            Id = Math.Abs(categoryId), // Ensure positive ID
            Name = categoryName ?? "Test Category",
            Slug = (categoryName ?? "test-category").ToLower().Replace(" ", "-"),
            IsActive = true
        };

        var product = new Product
        {
            Id = Math.Abs(productId), // Ensure positive ID
            CategoryId = category.Id, // Set foreign key to match category
            Name = productName ?? "Test Product",
            Description = "Test Description",
            Content = "Test Content",
            BasePrice = 10.00m,
            ImageUrl = "test.jpg",
            AverageRating = 4.5m,
            Category = category // Set navigation property
        };

        // Add product to category's collection to establish bidirectional relationship
        category.Products.Add(product);

        // Act & Assert: Verify foreign key relationship integrity
        
        // 1. Product should have a valid CategoryId that matches the Category's Id
        var foreignKeyMatches = product.CategoryId == category.Id;
        
        // 2. Product should have a Category navigation property that is not null
        var navigationPropertyExists = product.Category != null;
        
        // 3. The Category navigation property should reference the correct category
        var navigationPropertyCorrect = product.Category?.Id == category.Id;
        
        // 4. Category should contain the product in its Products collection
        var bidirectionalRelationship = category.Products?.Contains(product) ?? false;
        
        // 5. Verify that the relationship is navigable both ways
        var categoryFromProduct = product.Category;
        var productFromCategory = category.Products?.FirstOrDefault(p => p.Id == product.Id);
        var relationshipNavigable = categoryFromProduct != null && 
                                   productFromCategory != null &&
                                   categoryFromProduct.Id == category.Id &&
                                   productFromCategory.Id == product.Id;

        Assert.True(foreignKeyMatches && 
               navigationPropertyExists && 
               navigationPropertyCorrect && 
               bidirectionalRelationship && 
               relationshipNavigable);
    }

    /// <summary>
    /// Property test for ProductVariant-Product foreign key relationship integrity.
    /// Verifies that for any product variant with a product ID, the product should exist and be navigable through the relationship.
    /// </summary>
    [Property(MaxTest = 100)]
    public void ProductVariantProductForeignKeyIntegrity(int variantId, int productId, string size, string color)
    {
        // Arrange: Create a valid product and variant with proper relationship
        var product = new Product
        {
            Id = Math.Abs(productId), // Ensure positive ID
            CategoryId = 1,
            Name = "Test Product",
            Description = "Test Description",
            Content = "Test Content",
            BasePrice = 10.00m,
            ImageUrl = "test.jpg",
            AverageRating = 4.5m
        };

        var variant = new ProductVariant
        {
            Id = Math.Abs(variantId), // Ensure positive ID
            ProductId = product.Id, // Set foreign key to match product
            Size = size ?? "M",
            Color = color ?? "Blue",
            PriceModifier = 0.00m,
            StockQuantity = 10,
            Product = product // Set navigation property
        };

        // Add variant to product's collection to establish bidirectional relationship
        product.Variants.Add(variant);

        // Act & Assert: Verify foreign key relationship integrity
        
        // 1. Variant should have a valid ProductId that matches the Product's Id
        var foreignKeyMatches = variant.ProductId == product.Id;
        
        // 2. Variant should have a Product navigation property that is not null
        var navigationPropertyExists = variant.Product != null;
        
        // 3. The Product navigation property should reference the correct product
        var navigationPropertyCorrect = variant.Product?.Id == product.Id;
        
        // 4. Product should contain the variant in its Variants collection
        var bidirectionalRelationship = product.Variants?.Contains(variant) ?? false;
        
        // 5. Verify that the relationship is navigable both ways
        var productFromVariant = variant.Product;
        var variantFromProduct = product.Variants?.FirstOrDefault(v => v.Id == variant.Id);
        var relationshipNavigable = productFromVariant != null && 
                                   variantFromProduct != null &&
                                   productFromVariant.Id == product.Id &&
                                   variantFromProduct.Id == variant.Id;

        Assert.True(foreignKeyMatches && 
               navigationPropertyExists && 
               navigationPropertyCorrect && 
               bidirectionalRelationship && 
               relationshipNavigable);
    }

    /// <summary>
    /// Property test for Review-Product foreign key relationship integrity.
    /// Verifies that for any review with a product ID, the product should exist and be navigable through the relationship.
    /// </summary>
    [Property(MaxTest = 100)]
    public void ReviewProductForeignKeyIntegrity(int reviewId, int productId, int userId, int rating, string comment)
    {
        // Arrange: Create a valid product and review with proper relationship
        var product = new Product
        {
            Id = Math.Abs(productId), // Ensure positive ID
            CategoryId = 1,
            Name = "Test Product",
            Description = "Test Description",
            Content = "Test Content",
            BasePrice = 10.00m,
            ImageUrl = "test.jpg",
            AverageRating = 4.5m
        };

        var review = new Review
        {
            Id = Math.Abs(reviewId), // Ensure positive ID
            ProductId = product.Id, // Set foreign key to match product
            UserId = Math.Abs(userId), // Ensure positive user ID
            Rating = Math.Max(1, Math.Min(5, Math.Abs(rating))), // Clamp to 1-5 range
            Comment = comment ?? "Test comment",
            Product = product // Set navigation property
        };

        // Add review to product's collection to establish bidirectional relationship
        product.Reviews.Add(review);

        // Act & Assert: Verify foreign key relationship integrity
        
        // 1. Review should have a valid ProductId that matches the Product's Id
        var foreignKeyMatches = review.ProductId == product.Id;
        
        // 2. Review should have a Product navigation property that is not null
        var navigationPropertyExists = review.Product != null;
        
        // 3. The Product navigation property should reference the correct product
        var navigationPropertyCorrect = review.Product?.Id == product.Id;
        
        // 4. Product should contain the review in its Reviews collection
        var bidirectionalRelationship = product.Reviews?.Contains(review) ?? false;
        
        // 5. Verify that the relationship is navigable both ways
        var productFromReview = review.Product;
        var reviewFromProduct = product.Reviews?.FirstOrDefault(r => r.Id == review.Id);
        var relationshipNavigable = productFromReview != null && 
                                   reviewFromProduct != null &&
                                   productFromReview.Id == product.Id &&
                                   reviewFromProduct.Id == review.Id;

        Assert.True(foreignKeyMatches && 
               navigationPropertyExists && 
               navigationPropertyCorrect && 
               bidirectionalRelationship && 
               relationshipNavigable);
    }

    /// <summary>
    /// Property test for Product-Discount many-to-many relationship integrity.
    /// Verifies that the many-to-many relationship between products and discounts is properly established and navigable.
    /// </summary>
    [Property(MaxTest = 100)]
    public void ProductDiscountManyToManyIntegrity(int productId, int discountId, float discountPercent)
    {
        // Arrange: Create a valid product and discount with proper many-to-many relationship
        var validDiscountPercent = Math.Max(0.01f, Math.Min(1.0f, Math.Abs(discountPercent))); // Clamp to 0.01-1.0 range
        
        var product = new Product
        {
            Id = Math.Abs(productId), // Ensure positive ID
            CategoryId = 1,
            Name = "Test Product",
            Description = "Test Description",
            Content = "Test Content",
            BasePrice = 10.00m,
            ImageUrl = "test.jpg",
            AverageRating = 4.5m
        };

        var discount = new Discount
        {
            Id = Math.Abs(discountId), // Ensure positive ID
            DiscountPercent = validDiscountPercent,
            StartDate = DateTime.UtcNow.AddDays(-1), // Active discount
            EndDate = DateTime.UtcNow.AddDays(1)
        };

        // Establish many-to-many relationship
        product.Discounts.Add(discount);
        discount.Products.Add(product);

        // Act & Assert: Verify many-to-many relationship integrity
        
        // 1. Product should contain the discount in its Discounts collection
        var productContainsDiscount = product.Discounts.Contains(discount);
        
        // 2. Discount should contain the product in its Products collection
        var discountContainsProduct = discount.Products.Contains(product);
        
        // 3. Verify that the relationship is navigable both ways
        var discountFromProduct = product.Discounts.FirstOrDefault(d => d.Id == discount.Id);
        var productFromDiscount = discount.Products.FirstOrDefault(p => p.Id == product.Id);
        var relationshipNavigable = discountFromProduct != null && 
                                   productFromDiscount != null &&
                                   discountFromProduct.Id == discount.Id &&
                                   productFromDiscount.Id == product.Id;

        // 4. Verify collections are properly initialized
        var collectionsInitialized = product.Discounts != null && discount.Products != null;

        Assert.True(productContainsDiscount && 
               discountContainsProduct && 
               relationshipNavigable && 
               collectionsInitialized);
    }

    /// <summary>
    /// Comprehensive property test that verifies all foreign key relationships work correctly together.
    /// This test creates a complete entity graph and verifies all relationships are properly established.
    /// </summary>
    [Property(MaxTest = 100)]
    public void ComprehensiveForeignKeyRelationshipIntegrity(int categoryId, int productId, int variantId, int reviewId, int discountId)
    {
        // Arrange: Create a complete entity graph with all relationships
        var category = new Category
        {
            Id = Math.Abs(categoryId),
            Name = "Test Category",
            Slug = "test-category",
            IsActive = true
        };

        var product = new Product
        {
            Id = Math.Abs(productId),
            CategoryId = category.Id,
            Name = "Test Product",
            Description = "Test Description",
            Content = "Test Content",
            BasePrice = 10.00m,
            ImageUrl = "test.jpg",
            AverageRating = 4.5m,
            Category = category
        };

        var variant = new ProductVariant
        {
            Id = Math.Abs(variantId),
            ProductId = product.Id,
            Size = "M",
            Color = "Blue",
            PriceModifier = 0.00m,
            StockQuantity = 10,
            Product = product
        };

        var review = new Review
        {
            Id = Math.Abs(reviewId),
            ProductId = product.Id,
            UserId = 1,
            Rating = 5,
            Comment = "Great product!",
            Product = product
        };

        var discount = new Discount
        {
            Id = Math.Abs(discountId),
            DiscountPercent = 0.1f,
            StartDate = DateTime.UtcNow.AddDays(-1),
            EndDate = DateTime.UtcNow.AddDays(1)
        };

        // Establish all relationships
        category.Products.Add(product);
        product.Variants.Add(variant);
        product.Reviews.Add(review);
        product.Discounts.Add(discount);
        discount.Products.Add(product);

        // Act & Assert: Verify all relationships are intact
        
        // Product-Category relationship
        var productCategoryRelationship = product.CategoryId == category.Id &&
                                         product.Category == category &&
                                         category.Products.Contains(product);

        // Product-Variant relationship
        var productVariantRelationship = variant.ProductId == product.Id &&
                                        variant.Product == product &&
                                        product.Variants.Contains(variant);

        // Product-Review relationship
        var productReviewRelationship = review.ProductId == product.Id &&
                                       review.Product == product &&
                                       product.Reviews.Contains(review);

        // Product-Discount relationship
        var productDiscountRelationship = product.Discounts.Contains(discount) &&
                                         discount.Products.Contains(product);

        // Verify all entities are properly connected
        var allEntitiesConnected = product.Category != null &&
                                  product.Variants.Count > 0 &&
                                  product.Reviews.Count > 0 &&
                                  product.Discounts.Count > 0 &&
                                  category.Products.Count > 0 &&
                                  discount.Products.Count > 0;

        Assert.True(productCategoryRelationship && 
               productVariantRelationship && 
               productReviewRelationship && 
               productDiscountRelationship && 
               allEntitiesConnected);
    }
}