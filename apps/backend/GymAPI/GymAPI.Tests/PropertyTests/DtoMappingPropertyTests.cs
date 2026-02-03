using AutoMapper;
using FsCheck;
using FsCheck.Xunit;
using GymAPI.DTOs;
using GymAPI.Extensions;
using GymAPI.Mappings;
using GymAPI.Models;
using GymAPI.Services;
using Moq;

namespace GymAPI.Tests.PropertyTests
{
    public class DtoMappingPropertyTests
    {
        private readonly IMapper _mapper;
        private readonly Mock<IPricingService> _mockPricingService;

        public DtoMappingPropertyTests()
        {
            var config = new MapperConfiguration(cfg => cfg.AddProfile<MappingProfile>());
            _mapper = config.CreateMapper();
            _mockPricingService = new Mock<IPricingService>();
        }

        [Property(Arbitrary = new[] { typeof(ProductGenerators) })]
        public Property DtoMappingCompleteness_ShouldMapAllRequiredFields(Product product, DateTime currentDate)
        {
            // Feature: ecommerce-store, Property 11: DTO Mapping Completeness
            // **Validates: Requirements 5.1, 5.2, 5.3**
            
            // Arrange
            var expectedFinalPrice = product.BasePrice * 0.9m; // Simulate discount
            var expectedIsOnSale = product.Discounts.Any();
            var activeDiscount = product.Discounts.FirstOrDefault(d => 
                currentDate >= d.StartDate && currentDate <= d.EndDate);

            _mockPricingService.Setup(x => x.CalculateFinalPrice(product, currentDate))
                .Returns(expectedFinalPrice);
            _mockPricingService.Setup(x => x.IsOnSale(product, currentDate))
                .Returns(expectedIsOnSale);
            _mockPricingService.Setup(x => x.GetActiveDiscount(product, currentDate))
                .Returns(activeDiscount);

            // Act
            var productDto = product.ToProductDto(_mapper, _mockPricingService.Object, currentDate);

            // Assert - All basic properties should be mapped
            var basicPropertiesValid = 
                productDto.Id == product.Id &&
                productDto.Name == product.Name &&
                productDto.Description == product.Description &&
                productDto.Content == product.Content &&
                productDto.BasePrice == product.BasePrice &&
                productDto.ImageUrl == product.ImageUrl &&
                productDto.AverageRating == product.AverageRating;

            // Assert - Calculated properties should be set by PricingService
            var calculatedPropertiesValid = 
                productDto.FinalPrice == expectedFinalPrice &&
                productDto.IsOnSale == expectedIsOnSale;

            // Assert - Category should be mapped if exists
            var categoryMappingValid = product.Category == null || 
                (productDto.Category != null &&
                 productDto.Category.Id == product.Category.Id &&
                 productDto.Category.Name == product.Category.Name &&
                 productDto.Category.Slug == product.Category.Slug);

            // Assert - Variants should be mapped
            var variantsMappingValid = productDto.Variants.Count() == product.Variants.Count() &&
                productDto.Variants.All(v => product.Variants.Any(pv => 
                    pv.Id == v.Id && 
                    pv.Size == v.Size && 
                    pv.Color == v.Color &&
                    pv.PriceModifier == v.PriceModifier &&
                    pv.StockQuantity == v.StockQuantity));

            // Assert - Active discount should be mapped if exists
            var discountMappingValid = activeDiscount == null || 
                (productDto.ActiveDiscount != null &&
                 productDto.ActiveDiscount.Id == activeDiscount.Id &&
                 productDto.ActiveDiscount.DiscountPercent == activeDiscount.DiscountPercent &&
                 productDto.ActiveDiscount.StartDate == activeDiscount.StartDate &&
                 productDto.ActiveDiscount.EndDate == activeDiscount.EndDate);

            return (basicPropertiesValid && 
                   calculatedPropertiesValid && 
                   categoryMappingValid && 
                   variantsMappingValid && 
                   discountMappingValid)
                   .ToProperty()
                   .Label($"Basic: {basicPropertiesValid}, Calculated: {calculatedPropertiesValid}, " +
                          $"Category: {categoryMappingValid}, Variants: {variantsMappingValid}, " +
                          $"Discount: {discountMappingValid}");
        }

        [Property(Arbitrary = new[] { typeof(ProductGenerators) })]
        public Property DtoMappingCompleteness_ShouldHandleNullRelationships(Product product, DateTime currentDate)
        {
            // Feature: ecommerce-store, Property 11: DTO Mapping Completeness
            // **Validates: Requirements 5.1, 5.2, 5.3**
            
            // Arrange - Set relationships to null to test null handling
            product.Category = null!;
            product.Variants = new List<ProductVariant>();
            product.Discounts = new List<Discount>();

            _mockPricingService.Setup(x => x.CalculateFinalPrice(product, currentDate))
                .Returns(product.BasePrice);
            _mockPricingService.Setup(x => x.IsOnSale(product, currentDate))
                .Returns(false);
            _mockPricingService.Setup(x => x.GetActiveDiscount(product, currentDate))
                .Returns((Discount?)null);

            // Act
            var productDto = product.ToProductDto(_mapper, _mockPricingService.Object, currentDate);

            // Assert - Should handle null relationships gracefully
            var nullHandlingValid = 
                productDto.Category == null &&
                productDto.ActiveDiscount == null &&
                productDto.Variants != null &&
                !productDto.Variants.Any() &&
                productDto.FinalPrice == product.BasePrice &&
                productDto.IsOnSale == false;

            return nullHandlingValid
                .ToProperty()
                .Label($"Null handling validation failed");
        }

        [Property(Arbitrary = new[] { typeof(CategoryGenerators) })]
        public Property CategoryDtoMapping_ShouldMapAllFields(Category category)
        {
            // Feature: ecommerce-store, Property 11: DTO Mapping Completeness
            // **Validates: Requirements 5.1**
            
            // Act
            var categoryDto = _mapper.Map<CategoryDto>(category);

            // Assert
            var mappingValid = 
                categoryDto.Id == category.Id &&
                categoryDto.Name == category.Name &&
                categoryDto.Slug == category.Slug;

            return mappingValid
                .ToProperty()
                .Label($"Category mapping failed: Id={categoryDto.Id == category.Id}, " +
                       $"Name={categoryDto.Name == category.Name}, Slug={categoryDto.Slug == category.Slug}");
        }

        [Property(Arbitrary = new[] { typeof(DiscountGenerators) })]
        public Property DiscountDtoMapping_ShouldMapAllFields(Discount discount)
        {
            // Feature: ecommerce-store, Property 11: DTO Mapping Completeness
            // **Validates: Requirements 5.1**
            
            // Act
            var discountDto = _mapper.Map<DiscountDto>(discount);

            // Assert
            var mappingValid = 
                discountDto.Id == discount.Id &&
                discountDto.DiscountPercent == discount.DiscountPercent &&
                discountDto.StartDate == discount.StartDate &&
                discountDto.EndDate == discount.EndDate;

            return mappingValid
                .ToProperty()
                .Label($"Discount mapping failed: Id={discountDto.Id == discount.Id}, " +
                       $"Percent={discountDto.DiscountPercent == discount.DiscountPercent}, " +
                       $"StartDate={discountDto.StartDate == discount.StartDate}, " +
                       $"EndDate={discountDto.EndDate == discount.EndDate}");
        }

        [Property(Arbitrary = new[] { typeof(ProductVariantGenerators) })]
        public Property ProductVariantDtoMapping_ShouldMapAllFields(ProductVariant variant)
        {
            // Feature: ecommerce-store, Property 11: DTO Mapping Completeness
            // **Validates: Requirements 5.1**
            
            // Act
            var variantDto = _mapper.Map<ProductVariantDto>(variant);

            // Assert
            var mappingValid = 
                variantDto.Id == variant.Id &&
                variantDto.Size == variant.Size &&
                variantDto.Color == variant.Color &&
                variantDto.PriceModifier == variant.PriceModifier &&
                variantDto.StockQuantity == variant.StockQuantity;

            return mappingValid
                .ToProperty()
                .Label($"ProductVariant mapping failed: Id={variantDto.Id == variant.Id}, " +
                       $"Size={variantDto.Size == variant.Size}, Color={variantDto.Color == variant.Color}, " +
                       $"PriceModifier={variantDto.PriceModifier == variant.PriceModifier}, " +
                       $"StockQuantity={variantDto.StockQuantity == variant.StockQuantity}");
        }
    }
}