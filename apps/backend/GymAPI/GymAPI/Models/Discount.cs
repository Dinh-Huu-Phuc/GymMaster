namespace GymAPI.Models
{
    public class Discount
    {
        public int Id { get; set; }
        public float DiscountPercent { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public ICollection<Product> Products { get; set; } = new List<Product>();
    }
}