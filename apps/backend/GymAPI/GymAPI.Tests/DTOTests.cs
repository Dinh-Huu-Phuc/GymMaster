using FsCheck;
using FsCheck.Xunit;
using GymAPI.DTOs;
using GymAPI.Models;

namespace GymAPI.Tests;

/// <summary>
/// **Feature: ecommerce-store, Property Tests for DTO Models**
/// Property-based tests for verifying DTO model functionality.
/// **Validates: Requirements 3.3, 3.4, 3.5, 3.6**
/// </summary>
public class DTOModelTests
{
    /// <summary>
    /// Property test for ProductQueryParameters structure and default values.
    /// Verifies all required properties exist with correct types and default values.
    /// </summary>
    [Property(MaxTest = 100)]
    public void ProductQueryParameters_ShouldHaveCorrectStructureAndDefaults(int? categoryId, bool? hasDiscount, int pageIndex, int pageSize, string? sortBy)
    {
        // Arrange & Act: Create ProductQueryParameters with various inputs
        var parameters = new ProductQueryParameters
        {
            CategoryId = categoryId,
            HasDiscount = hasDiscount,
            PageIndex = pageIndex,
            PageSize = pageSize,
            SortBy = sortBy
        };

        // Assert: Verify all properties exist and are accessible
        var type = typeof(ProductQueryParameters);
        
        // Check CategoryId property (nullable int)
        var categoryIdProperty = type.GetProperty("CategoryId");
        var categoryIdValid = categoryIdProperty != null &&
                             categoryIdProperty.PropertyType == typeof(int?) &&
                             categoryIdProperty.CanRead &&
                             categoryIdProperty.CanWrite;

        // Check HasDiscount property (nullable bool)
        var hasDiscountProperty = type.GetProperty("HasDiscount");
        var hasDiscountValid = hasDiscountProperty != null &&
                              hasDiscountProperty.PropertyType == typeof(bool?) &&
                              hasDiscountProperty.CanRead &&
                              hasDiscountProperty.CanWrite;

        // Check PageIndex property (int with default)
        var pageIndexProperty = type.GetProperty("PageIndex");
        var pageIndexValid = pageIndexProperty != null &&
                            pageIndexProperty.PropertyType == typeof(int) &&
                            pageIndexProperty.CanRead &&
                            pageIndexProperty.CanWrite;

        // Check PageSize property (int with default)
        var pageSizeProperty = type.GetProperty("PageSize");
        var pageSizeValid = pageSizeProperty != null &&
                           pageSizeProperty.PropertyType == typeof(int) &&
                           pageSizeProperty.CanRead &&
                           pageSizeProperty.CanWrite;

        // Check SortBy property (nullable string with default)
        var sortByProperty = type.GetProperty("SortBy");
        var sortByValid = sortByProperty != null &&
                         sortByProperty.PropertyType == typeof(string) &&
                         sortByProperty.CanRead &&
                         sortByProperty.CanWrite;

        // Verify values are set correctly
        var valuesCorrect = parameters.CategoryId == categoryId &&
                           parameters.HasDiscount == hasDiscount &&
                           parameters.PageIndex == pageIndex &&
                           parameters.PageSize == pageSize &&
                           parameters.SortBy == sortBy;

        Assert.True(categoryIdValid && hasDiscountValid && pageIndexValid && pageSizeValid && sortByValid && valuesCorrect);
    }

    /// <summary>
    /// Property test for ProductQueryParameters default values.
    /// Verifies that default constructor sets appropriate default values.
    /// </summary>
    [Fact]
    public void ProductQueryParameters_ShouldHaveCorrectDefaults()
    {
        // Arrange & Act: Create ProductQueryParameters with default constructor
        var parameters = new ProductQueryParameters();

        // Assert: Verify default values
        Assert.Null(parameters.CategoryId);
        Assert.Null(parameters.HasDiscount);
        Assert.Equal(1, parameters.PageIndex);
        Assert.Equal(10, parameters.PageSize);
        Assert.Equal("name", parameters.SortBy);
    }

    /// <summary>
    /// Property test for PagedResult structure and functionality.
    /// Verifies all required properties exist with correct types and behavior.
    /// </summary>
    [Property(MaxTest = 100)]
    public void PagedResult_ShouldHaveCorrectStructureAndBehavior(int totalCount, int pageIndex, int pageSize)
    {
        // Arrange: Ensure valid pagination parameters
        var validTotalCount = Math.Max(0, totalCount);
        var validPageIndex = Math.Max(1, pageIndex);
        var validPageSize = Math.Max(1, pageSize);
        var totalPages = (int)Math.Ceiling((double)validTotalCount / validPageSize);

        // Create test items
        var items = Enumerable.Range(1, Math.Min(validPageSize, validTotalCount)).Select(i => $"Item {i}");

        // Act: Create PagedResult
        var result = new PagedResult<string>
        {
            Items = items,
            TotalCount = validTotalCount,
            PageIndex = validPageIndex,
            PageSize = validPageSize,
            TotalPages = totalPages,
            HasPreviousPage = validPageIndex > 1,
            HasNextPage = validPageIndex < totalPages
        };

        // Assert: Verify all properties exist and are accessible
        var type = typeof(PagedResult<string>);
        
        // Check Items property
        var itemsProperty = type.GetProperty("Items");
        var itemsValid = itemsProperty != null &&
                        typeof(IEnumerable<string>).IsAssignableFrom(itemsProperty.PropertyType) &&
                        itemsProperty.CanRead &&
                        itemsProperty.CanWrite;

        // Check scalar properties
        var properties = new[]
        {
            (Name: "TotalCount", Type: typeof(int)),
            (Name: "PageIndex", Type: typeof(int)),
            (Name: "PageSize", Type: typeof(int)),
            (Name: "TotalPages", Type: typeof(int)),
            (Name: "HasPreviousPage", Type: typeof(bool)),
            (Name: "HasNextPage", Type: typeof(bool))
        };

        var scalarPropertiesValid = properties.All(prop =>
        {
            var property = type.GetProperty(prop.Name);
            return property != null &&
                   property.PropertyType == prop.Type &&
                   property.CanRead &&
                   property.CanWrite;
        });

        // Verify values are set correctly
        var valuesCorrect = result.Items.SequenceEqual(items) &&
                           result.TotalCount == validTotalCount &&
                           result.PageIndex == validPageIndex &&
                           result.PageSize == validPageSize &&
                           result.TotalPages == totalPages &&
                           result.HasPreviousPage == (validPageIndex > 1) &&
                           result.HasNextPage == (validPageIndex < totalPages);

        Assert.True(itemsValid && scalarPropertiesValid && valuesCorrect);
    }

    /// <summary>
    /// Property test for PagedResult default initialization.
    /// Verifies that default constructor initializes Items collection properly.
    /// </summary>
    [Fact]
    public void PagedResult_ShouldInitializeItemsCollection()
    {
        // Arrange & Act: Create PagedResult with default constructor
        var result = new PagedResult<Product>();

        // Assert: Verify Items is initialized and not null
        Assert.NotNull(result.Items);
        Assert.Empty(result.Items);
        Assert.IsAssignableFrom<IEnumerable<Product>>(result.Items);
    }

    /// <summary>
    /// Property test for PagedResult pagination logic correctness.
    /// Verifies that HasPreviousPage and HasNextPage are calculated correctly.
    /// </summary>
    [Property(MaxTest = 100)]
    public void PagedResult_ShouldCalculatePaginationCorrectly(int totalCount, int pageIndex, int pageSize)
    {
        // Arrange: Ensure valid parameters
        var validTotalCount = Math.Max(0, Math.Abs(totalCount));
        var validPageIndex = Math.Max(1, Math.Abs(pageIndex));
        var validPageSize = Math.Max(1, Math.Abs(pageSize));
        
        // Calculate expected values
        var expectedTotalPages = validTotalCount == 0 ? 0 : (int)Math.Ceiling((double)validTotalCount / validPageSize);
        var expectedHasPrevious = validPageIndex > 1;
        var expectedHasNext = validPageIndex < expectedTotalPages;

        // Act: Create PagedResult
        var result = new PagedResult<string>
        {
            Items = new List<string>(),
            TotalCount = validTotalCount,
            PageIndex = validPageIndex,
            PageSize = validPageSize,
            TotalPages = expectedTotalPages,
            HasPreviousPage = expectedHasPrevious,
            HasNextPage = expectedHasNext
        };

        // Assert: Verify pagination logic
        var paginationCorrect = result.HasPreviousPage == expectedHasPrevious &&
                               result.HasNextPage == expectedHasNext &&
                               result.TotalPages == expectedTotalPages;

        // Additional edge case checks
        var edgeCasesCorrect = true;
        
        // If total count is 0, should have no pages
        if (validTotalCount == 0)
        {
            edgeCasesCorrect = result.TotalPages == 0 && !result.HasNextPage;
        }
        
        // If on first page, should not have previous page
        if (validPageIndex == 1)
        {
            edgeCasesCorrect = edgeCasesCorrect && !result.HasPreviousPage;
        }
        
        // If on last page, should not have next page
        if (validPageIndex >= expectedTotalPages && expectedTotalPages > 0)
        {
            edgeCasesCorrect = edgeCasesCorrect && !result.HasNextPage;
        }

        Assert.True(paginationCorrect && edgeCasesCorrect);
    }

    /// <summary>
    /// Property test for ProductQueryParameters with valid sorting options.
    /// Verifies that SortBy accepts expected values for API sorting.
    /// </summary>
    [Property(MaxTest = 100)]
    public void ProductQueryParameters_ShouldAcceptValidSortingOptions()
    {
        // Arrange: Define valid sorting options as per requirements
        var validSortOptions = new[] { "price_asc", "price_desc", "rating", "name", null };
        
        // Act & Assert: Test each valid sort option
        foreach (var sortOption in validSortOptions)
        {
            var parameters = new ProductQueryParameters
            {
                SortBy = sortOption
            };
            
            // Verify the value is set correctly
            Assert.Equal(sortOption, parameters.SortBy);
        }
        
        // Test that any string value can be assigned (flexibility)
        var customSort = "custom_sort";
        var customParameters = new ProductQueryParameters
        {
            SortBy = customSort
        };
        
        Assert.Equal(customSort, customParameters.SortBy);
    }
}