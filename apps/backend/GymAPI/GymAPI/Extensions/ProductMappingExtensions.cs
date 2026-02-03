using AutoMapper;
using GymAPI.DTOs;
using GymAPI.Models;
using GymAPI.Services;

namespace GymAPI.Extensions
{
    public static class ProductMappingExtensions
    {
        public static ProductDto ToProductDto(this Product product, IMapper mapper, IPricingService pricingService, DateTime? currentDate = null)
        {
            var currentDateTime = currentDate ?? DateTime.UtcNow;
            
            // Map basic properties
            var productDto = mapper.Map<ProductDto>(product);
            
            // Calculate pricing information
            productDto.FinalPrice = pricingService.CalculateFinalPrice(product, currentDateTime);
            productDto.IsOnSale = pricingService.IsOnSale(product, currentDateTime);
            
            // Set active discount if exists
            var activeDiscount = pricingService.GetActiveDiscount(product, currentDateTime);
            if (activeDiscount != null)
            {
                productDto.ActiveDiscount = mapper.Map<DiscountDto>(activeDiscount);
            }
            
            return productDto;
        }

        public static IEnumerable<ProductDto> ToProductDtos(this IEnumerable<Product> products, IMapper mapper, IPricingService pricingService, DateTime? currentDate = null)
        {
            return products.Select(p => p.ToProductDto(mapper, pricingService, currentDate));
        }
    }
}