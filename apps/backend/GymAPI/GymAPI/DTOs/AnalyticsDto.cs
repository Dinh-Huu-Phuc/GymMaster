namespace GymAPI.DTOs
{
    public class RevenueStatisticsDto
    {
        public decimal TotalRevenue { get; set; }
        public int TotalCount { get; set; }
        public List<RevenueDetailDto> Details { get; set; } = new();
    }

    public class RevenueDetailDto
    {
        public int Id { get; set; }
        public DateTime Date { get; set; }
        public decimal Amount { get; set; }
        public string Description { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
    }
}
