using GymAPI.Models;

namespace GymAPI.Repositories
{
    public interface IReviewRepository
    {
        Task<IEnumerable<Review>> GetAllReviewsAsync();
        Task<Review?> GetReviewByIdAsync(int id);
        Task<IEnumerable<Review>> GetReviewsByProductIdAsync(int productId);
        Task<IEnumerable<Review>> GetReviewsByUserIdAsync(int userId);
        Task<IEnumerable<Review>> GetReviewsByRatingAsync(int rating);
        Task<Review> CreateReviewAsync(Review review);
        Task<Review?> UpdateReviewAsync(int id, Review review);
        Task<bool> DeleteReviewAsync(int id);
        Task<bool> ReviewExistsAsync(int id);
        Task<decimal> GetAverageRatingByProductIdAsync(int productId);
        Task<int> GetReviewCountByProductIdAsync(int productId);
    }
}