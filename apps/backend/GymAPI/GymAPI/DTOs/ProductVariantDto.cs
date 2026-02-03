namespace GymAPI.DTOs
{
    public class ProductVariantDto
    {
        public int Id { get; set; }
        public string Size { get; set; } = string.Empty;
        public string Color { get; set; } = string.Empty;
        public decimal PriceModifier { get; set; }
        public int StockQuantity { get; set; }
    }
}