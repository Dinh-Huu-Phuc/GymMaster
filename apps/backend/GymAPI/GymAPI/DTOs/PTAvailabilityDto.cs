namespace GymAPI.DTOs
{
    public class PTAvailabilityDto
    {
        public int Id { get; set; }
        public int StaffId { get; set; }
        public string? StaffName { get; set; }
        public DayOfWeek DayOfWeek { get; set; }
        public string? DayOfWeekName { get; set; }
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
        public string? StartTimeFormatted { get; set; }
        public string? EndTimeFormatted { get; set; }
        public bool IsAvailable { get; set; }
    }

    public class CreatePTAvailabilityDto
    {
        public int StaffId { get; set; }
        public DayOfWeek DayOfWeek { get; set; }
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
        public bool IsAvailable { get; set; } = true;
    }

    public class UpdatePTAvailabilityDto
    {
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
        public bool IsAvailable { get; set; }
    }

    public class PTAvailableSlotDto
    {
        public int StaffId { get; set; }
        public string? StaffName { get; set; }
        public DateTime Date { get; set; }
        public List<TimeSlot>? AvailableSlots { get; set; }
    }

    public class TimeSlot
    {
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
        public string? StartTimeFormatted { get; set; }
        public string? EndTimeFormatted { get; set; }
        public bool IsBooked { get; set; }
    }
}
