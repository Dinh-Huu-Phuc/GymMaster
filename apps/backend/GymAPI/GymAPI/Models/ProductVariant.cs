namespace GymAPI.Models
{
    public class ProductVariant
    {
        public int Id { get; set; }
        public int ProductId { get; set; }
        public string Size { get; set; } = string.Empty;
        public string Color { get; set; } = string.Empty;
        public decimal PriceModifier { get; set; }
        public int StockQuantity { get; set; }
        public Product Product { get; set; } = null!;
    }
}