namespace GymAPI.DTOs
{
    public class DiscountDto
    {
        public int Id { get; set; }
        public float DiscountPercent { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
    }
}