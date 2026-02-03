namespace GymAPI.Models
{
    public class Category
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Slug { get; set; } = string.Empty;
        public bool IsActive { get; set; } = true;
        
        // Navigation property for one-to-many relationship with Products
        public ICollection<Product> Products { get; set; } = new List<Product>();
    }
}