using AutoMapper;
using GymAPI.DTOs;
using GymAPI.Models;
using GymAPI.Services;

namespace GymAPI.Mappings
{
    public class MappingProfile : Profile
    {
        public MappingProfile()
        {
            // Category mappings (bidirectional)
            CreateMap<Category, CategoryDto>();
            CreateMap<CategoryDto, Category>()
                .ForMember(dest => dest.Products, opt => opt.Ignore()); // Don't map navigation property

            // Discount mappings (bidirectional)
            CreateMap<Discount, DiscountDto>();
            CreateMap<DiscountDto, Discount>()
                .ForMember(dest => dest.Products, opt => opt.Ignore()); // Don't map navigation property

            // ProductVariant mappings (bidirectional)
            CreateMap<ProductVariant, ProductVariantDto>();
            CreateMap<ProductVariantDto, ProductVariant>()
                .ForMember(dest => dest.Product, opt => opt.Ignore()); // Don't map navigation property

            // Review mappings (bidirectional)
            CreateMap<Review, ReviewDto>();
            CreateMap<ReviewDto, Review>()
                .ForMember(dest => dest.Product, opt => opt.Ignore()); // Don't map navigation property

            // Product mapping with complex calculated fields
            CreateMap<Product, ProductDto>()
                .ForMember(dest => dest.FinalPrice, opt => opt.Ignore()) // Will be calculated by PricingService
                .ForMember(dest => dest.IsOnSale, opt => opt.Ignore()) // Will be calculated by PricingService
                .ForMember(dest => dest.ActiveDiscount, opt => opt.Ignore()) // Will be set by PricingService
                .ForMember(dest => dest.Category, opt => opt.MapFrom(src => src.Category))
                .ForMember(dest => dest.Variants, opt => opt.MapFrom(src => src.Variants));

            // Create and Update Product DTOs
            CreateMap<CreateProductDto, Product>()
                .ForMember(dest => dest.Id, opt => opt.Ignore())
                .ForMember(dest => dest.Category, opt => opt.Ignore())
                .ForMember(dest => dest.Variants, opt => opt.Ignore())
                .ForMember(dest => dest.Reviews, opt => opt.Ignore())
                .ForMember(dest => dest.Discounts, opt => opt.Ignore());

            CreateMap<UpdateProductDto, Product>()
                .ForMember(dest => dest.Id, opt => opt.Ignore())
                .ForMember(dest => dest.Category, opt => opt.Ignore())
                .ForMember(dest => dest.Variants, opt => opt.Ignore())
                .ForMember(dest => dest.Reviews, opt => opt.Ignore())
                .ForMember(dest => dest.Discounts, opt => opt.Ignore());
        }
    }
}