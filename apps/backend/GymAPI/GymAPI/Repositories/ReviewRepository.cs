using Microsoft.EntityFrameworkCore;
using GymAPI.Data;
using GymAPI.Models;

namespace GymAPI.Repositories
{
    public class ReviewRepository : IReviewRepository
    {
        private readonly GymDbContext _context;

        public ReviewRepository(GymDbContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<Review>> GetAllReviewsAsync()
        {
            return await _context.Reviews
                .Include(r => r.Product)
                .OrderByDescending(r => r.Id)
                .ToListAsync();
        }

        public async Task<Review?> GetReviewByIdAsync(int id)
        {
            return await _context.Reviews
                .Include(r => r.Product)
                .FirstOrDefaultAsync(r => r.Id == id);
        }

        public async Task<IEnumerable<Review>> GetReviewsByProductIdAsync(int productId)
        {
            return await _context.Reviews
                .Include(r => r.Product)
                .Where(r => r.ProductId == productId)
                .OrderByDescending(r => r.Id)
                .ToListAsync();
        }

        public async Task<IEnumerable<Review>> GetReviewsByUserIdAsync(int userId)
        {
            return await _context.Reviews
                .Include(r => r.Product)
                .Where(r => r.UserId == userId)
                .OrderByDescending(r => r.Id)
                .ToListAsync();
        }

        public async Task<IEnumerable<Review>> GetReviewsByRatingAsync(int rating)
        {
            return await _context.Reviews
                .Include(r => r.Product)
                .Where(r => r.Rating == rating)
                .OrderByDescending(r => r.Id)
                .ToListAsync();
        }

        public async Task<Review> CreateReviewAsync(Review review)
        {
            _context.Reviews.Add(review);
            await _context.SaveChangesAsync();
            
            // Update product average rating
            await UpdateProductAverageRating(review.ProductId);
            
            return review;
        }

        public async Task<Review?> UpdateReviewAsync(int id, Review review)
        {
            var existingReview = await _context.Reviews.FindAsync(id);
            if (existingReview == null)
            {
                return null;
            }

            existingReview.Rating = review.Rating;
            existingReview.Comment = review.Comment;

            await _context.SaveChangesAsync();
            
            // Update product average rating
            await UpdateProductAverageRating(existingReview.ProductId);
            
            return existingReview;
        }

        public async Task<bool> DeleteReviewAsync(int id)
        {
            var review = await _context.Reviews.FindAsync(id);
            if (review == null)
            {
                return false;
            }

            var productId = review.ProductId;
            _context.Reviews.Remove(review);
            await _context.SaveChangesAsync();
            
            // Update product average rating
            await UpdateProductAverageRating(productId);
            
            return true;
        }

        public async Task<bool> ReviewExistsAsync(int id)
        {
            return await _context.Reviews.AnyAsync(r => r.Id == id);
        }

        public async Task<decimal> GetAverageRatingByProductIdAsync(int productId)
        {
            var reviews = await _context.Reviews
                .Where(r => r.ProductId == productId)
                .ToListAsync();

            if (!reviews.Any())
            {
                return 0;
            }

            return (decimal)reviews.Average(r => r.Rating);
        }

        public async Task<int> GetReviewCountByProductIdAsync(int productId)
        {
            return await _context.Reviews
                .CountAsync(r => r.ProductId == productId);
        }

        private async Task UpdateProductAverageRating(int productId)
        {
            var product = await _context.Products.FindAsync(productId);
            if (product != null)
            {
                var averageRating = await GetAverageRatingByProductIdAsync(productId);
                product.AverageRating = averageRating;
                await _context.SaveChangesAsync();
            }
        }
    }
}