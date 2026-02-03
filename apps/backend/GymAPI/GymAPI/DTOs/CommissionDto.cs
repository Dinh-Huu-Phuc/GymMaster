namespace GymAPI.DTOs
{
    public class CommissionDto
    {
        public int Id { get; set; }
        public int BookingId { get; set; }
        public int TrainerId { get; set; }
        public string TrainerName { get; set; } = string.Empty;
        public decimal SessionPrice { get; set; }
        public decimal GymRevenue { get; set; }
        public decimal PTCommission { get; set; }
        public DateTime CompletedAt { get; set; }
        public string CompletedByName { get; set; } = string.Empty;
    }

    public class CommissionDetailDto
    {
        public int Id { get; set; }
        public DateTime CompletedAt { get; set; }
        public string TrainerName { get; set; } = string.Empty;
        public string MemberName { get; set; } = string.Empty;
        public decimal SessionPrice { get; set; }
        public decimal GymRevenue { get; set; }
        public decimal PTCommission { get; set; }
        public string Status { get; set; } = string.Empty;
    }

    public class CommissionByPTDto
    {
        public int TrainerId { get; set; }
        public string TrainerName { get; set; } = string.Empty;
        public int TotalSessions { get; set; }
        public decimal TotalRevenue { get; set; }
        public decimal TotalCommission { get; set; }
    }

    public class CommissionByMonthDto
    {
        public int Year { get; set; }
        public int Month { get; set; }
        public int TotalSessions { get; set; }
        public decimal TotalRevenue { get; set; }
        public decimal TotalGymRevenue { get; set; }
        public decimal TotalPTCommission { get; set; }
    }

    public class CommissionFilterDto
    {
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        public int? TrainerId { get; set; }
        public string? Month { get; set; } // Format: "YYYY-MM"
    }
}
