namespace GymAPI.Services
{
    public interface IRatingService
    {
        Task<RatingResult> SaveRatingAsync(int bookingId, int userId, int rating, string? review);
        Task<decimal> CalculateAverageRatingAsync(int trainerId);
    }

    public class RatingResult
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public decimal? NewAverageRating { get; set; }
    }
}
