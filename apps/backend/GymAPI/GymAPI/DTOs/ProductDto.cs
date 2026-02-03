namespace GymAPI.DTOs
{
    public class ProductDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Content { get; set; } = string.Empty;
        public decimal BasePrice { get; set; }
        public decimal FinalPrice { get; set; }
        public bool IsOnSale { get; set; }
        public string ImageUrl { get; set; } = string.Empty;
        public decimal AverageRating { get; set; }
        public CategoryDto? Category { get; set; }
        public DiscountDto? ActiveDiscount { get; set; }
        public IEnumerable<ProductVariantDto> Variants { get; set; } = new List<ProductVariantDto>();
    }
}