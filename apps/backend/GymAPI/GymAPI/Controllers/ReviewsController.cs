using Microsoft.AspNetCore.Mvc;
using GymAPI.DTOs;
using GymAPI.Repositories;
using GymAPI.Models;
using AutoMapper;

namespace GymAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ReviewsController : ControllerBase
    {
        private readonly IReviewRepository _reviewRepository;
        private readonly IMapper _mapper;

        public ReviewsController(IReviewRepository reviewRepository, IMapper mapper)
        {
            _reviewRepository = reviewRepository;
            _mapper = mapper;
        }

        /// <summary>
        /// Get all reviews
        /// </summary>
        /// <returns>List of all reviews</returns>
        [HttpGet]
        public async Task<ActionResult<IEnumerable<ReviewDto>>> GetReviews()
        {
            try
            {
                var reviews = await _reviewRepository.GetAllReviewsAsync();
                var reviewDtos = _mapper.Map<IEnumerable<ReviewDto>>(reviews);
                return Ok(reviewDtos);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = "An error occurred while processing your request" });
            }
        }

        /// <summary>
        /// Get a specific review by ID
        /// </summary>
        /// <param name="id">Review ID</param>
        /// <returns>Review details</returns>
        [HttpGet("{id}")]
        public async Task<ActionResult<ReviewDto>> GetReview(int id)
        {
            try
            {
                if (id <= 0)
                {
                    return BadRequest(new { success = false, message = "Review ID must be greater than 0" });
                }

                var review = await _reviewRepository.GetReviewByIdAsync(id);
                if (review == null)
                {
                    return NotFound(new { success = false, message = $"Review with ID {id} not found" });
                }

                var reviewDto = _mapper.Map<ReviewDto>(review);
                return Ok(reviewDto);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = "An error occurred while processing your request" });
            }
        }

        /// <summary>
        /// Get reviews for a specific product
        /// </summary>
        /// <param name="productId">Product ID</param>
        /// <returns>List of reviews for the product</returns>
        [HttpGet("product/{productId}")]
        public async Task<ActionResult<IEnumerable<ReviewDto>>> GetReviewsByProduct(int productId)
        {
            try
            {
                if (productId <= 0)
                {
                    return BadRequest(new { success = false, message = "Product ID must be greater than 0" });
                }

                var reviews = await _reviewRepository.GetReviewsByProductIdAsync(productId);
                var reviewDtos = _mapper.Map<IEnumerable<ReviewDto>>(reviews);
                return Ok(reviewDtos);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = "An error occurred while processing your request" });
            }
        }

        /// <summary>
        /// Get reviews by a specific user
        /// </summary>
        /// <param name="userId">User ID</param>
        /// <returns>List of reviews by the user</returns>
        [HttpGet("user/{userId}")]
        public async Task<ActionResult<IEnumerable<ReviewDto>>> GetReviewsByUser(int userId)
        {
            try
            {
                if (userId <= 0)
                {
                    return BadRequest(new { success = false, message = "User ID must be greater than 0" });
                }

                var reviews = await _reviewRepository.GetReviewsByUserIdAsync(userId);
                var reviewDtos = _mapper.Map<IEnumerable<ReviewDto>>(reviews);
                return Ok(reviewDtos);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = "An error occurred while processing your request" });
            }
        }

        /// <summary>
        /// Get reviews by rating
        /// </summary>
        /// <param name="rating">Rating (1-5)</param>
        /// <returns>List of reviews with the specified rating</returns>
        [HttpGet("rating/{rating}")]
        public async Task<ActionResult<IEnumerable<ReviewDto>>> GetReviewsByRating(int rating)
        {
            try
            {
                if (rating < 1 || rating > 5)
                {
                    return BadRequest(new { success = false, message = "Rating must be between 1 and 5" });
                }

                var reviews = await _reviewRepository.GetReviewsByRatingAsync(rating);
                var reviewDtos = _mapper.Map<IEnumerable<ReviewDto>>(reviews);
                return Ok(reviewDtos);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = "An error occurred while processing your request" });
            }
        }

        /// <summary>
        /// Get average rating for a product
        /// </summary>
        /// <param name="productId">Product ID</param>
        /// <returns>Average rating and review count</returns>
        [HttpGet("product/{productId}/average")]
        public async Task<ActionResult> GetProductAverageRating(int productId)
        {
            try
            {
                if (productId <= 0)
                {
                    return BadRequest(new { success = false, message = "Product ID must be greater than 0" });
                }

                var averageRating = await _reviewRepository.GetAverageRatingByProductIdAsync(productId);
                var reviewCount = await _reviewRepository.GetReviewCountByProductIdAsync(productId);

                return Ok(new 
                { 
                    productId = productId,
                    averageRating = averageRating,
                    reviewCount = reviewCount
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = "An error occurred while processing your request" });
            }
        }

        /// <summary>
        /// Create a new review
        /// </summary>
        /// <param name="reviewDto">Review data</param>
        /// <returns>Created review</returns>
        [HttpPost]
        public async Task<ActionResult<ReviewDto>> CreateReview([FromBody] ReviewDto reviewDto)
        {
            try
            {
                if (reviewDto == null)
                {
                    return BadRequest(new { success = false, message = "Review data is required" });
                }

                var validationErrors = new List<string>();

                if (reviewDto.UserId <= 0)
                {
                    validationErrors.Add("User ID must be greater than 0");
                }

                if (reviewDto.ProductId <= 0)
                {
                    validationErrors.Add("Product ID must be greater than 0");
                }

                if (reviewDto.Rating < 1 || reviewDto.Rating > 5)
                {
                    validationErrors.Add("Rating must be between 1 and 5");
                }

                if (string.IsNullOrWhiteSpace(reviewDto.Comment))
                {
                    validationErrors.Add("Comment is required");
                }

                if (validationErrors.Any())
                {
                    return BadRequest(new { success = false, message = "Validation failed", errors = validationErrors });
                }

                var review = _mapper.Map<Review>(reviewDto);
                var createdReview = await _reviewRepository.CreateReviewAsync(review);
                var createdReviewDto = _mapper.Map<ReviewDto>(createdReview);

                return CreatedAtAction(nameof(GetReview), new { id = createdReview.Id }, createdReviewDto);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = "An error occurred while processing your request" });
            }
        }

        /// <summary>
        /// Update an existing review
        /// </summary>
        /// <param name="id">Review ID</param>
        /// <param name="reviewDto">Updated review data</param>
        /// <returns>Updated review</returns>
        [HttpPut("{id}")]
        public async Task<ActionResult<ReviewDto>> UpdateReview(int id, [FromBody] ReviewDto reviewDto)
        {
            try
            {
                if (id <= 0)
                {
                    return BadRequest(new { success = false, message = "Review ID must be greater than 0" });
                }

                if (reviewDto == null)
                {
                    return BadRequest(new { success = false, message = "Review data is required" });
                }

                var validationErrors = new List<string>();

                if (reviewDto.Rating < 1 || reviewDto.Rating > 5)
                {
                    validationErrors.Add("Rating must be between 1 and 5");
                }

                if (string.IsNullOrWhiteSpace(reviewDto.Comment))
                {
                    validationErrors.Add("Comment is required");
                }

                if (validationErrors.Any())
                {
                    return BadRequest(new { success = false, message = "Validation failed", errors = validationErrors });
                }

                var review = _mapper.Map<Review>(reviewDto);
                var updatedReview = await _reviewRepository.UpdateReviewAsync(id, review);

                if (updatedReview == null)
                {
                    return NotFound(new { success = false, message = $"Review with ID {id} not found" });
                }

                var updatedReviewDto = _mapper.Map<ReviewDto>(updatedReview);
                return Ok(updatedReviewDto);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = "An error occurred while processing your request" });
            }
        }

        /// <summary>
        /// Delete a review
        /// </summary>
        /// <param name="id">Review ID</param>
        /// <returns>Success status</returns>
        [HttpDelete("{id}")]
        public async Task<ActionResult> DeleteReview(int id)
        {
            try
            {
                if (id <= 0)
                {
                    return BadRequest(new { success = false, message = "Review ID must be greater than 0" });
                }

                var deleted = await _reviewRepository.DeleteReviewAsync(id);
                if (!deleted)
                {
                    return NotFound(new { success = false, message = $"Review with ID {id} not found" });
                }

                return Ok(new { success = true, message = "Review deleted successfully" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = "An error occurred while processing your request" });
            }
        }
    }
}