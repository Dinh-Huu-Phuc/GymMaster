using AutoMapper;
using GymAPI.DTOs;
using GymAPI.Models;
using GymAPI.Repositories;
using Microsoft.AspNetCore.Mvc;

namespace GymAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class DiscountsController : ControllerBase
    {
        private readonly IDiscountRepository _discountRepository;
        private readonly IMapper _mapper;

        public DiscountsController(IDiscountRepository discountRepository, IMapper mapper)
        {
            _discountRepository = discountRepository;
            _mapper = mapper;
        }

        /// <summary>
        /// Get all discounts
        /// </summary>
        /// <returns>List of all discounts</returns>
        [HttpGet]
        public async Task<ActionResult<IEnumerable<DiscountDto>>> GetDiscounts()
        {
            try
            {
                var discounts = await _discountRepository.GetAllDiscountsAsync();
                var discountDtos = _mapper.Map<IEnumerable<DiscountDto>>(discounts);
                return Ok(discountDtos);
            }
            catch (Exception ex)
            {
                return StatusCode(
                    500,
                    new
                    {
                        success = false,
                        message = "An error occurred while processing your request",
                    }
                );
            }
        }

        /// <summary>
        /// Get active discounts only
        /// </summary>
        /// <returns>List of active discounts</returns>
        [HttpGet("active")]
        public async Task<ActionResult<IEnumerable<DiscountDto>>> GetActiveDiscounts()
        {
            try
            {
                var discounts = await _discountRepository.GetActiveDiscountsAsync();
                var discountDtos = _mapper.Map<IEnumerable<DiscountDto>>(discounts);
                return Ok(discountDtos);
            }
            catch (Exception ex)
            {
                return StatusCode(
                    500,
                    new
                    {
                        success = false,
                        message = "An error occurred while processing your request",
                    }
                );
            }
        }

        /// <summary>
        /// Get a specific discount by ID
        /// </summary>
        /// <param name="id">Discount ID</param>
        /// <returns>Discount details</returns>
        [HttpGet("{id}")]
        public async Task<ActionResult<DiscountDto>> GetDiscount(int id)
        {
            try
            {
                if (id <= 0)
                {
                    return BadRequest(
                        new { success = false, message = "Discount ID must be greater than 0" }
                    );
                }

                var discount = await _discountRepository.GetDiscountByIdAsync(id);
                if (discount == null)
                {
                    return NotFound(
                        new { success = false, message = $"Discount with ID {id} not found" }
                    );
                }

                var discountDto = _mapper.Map<DiscountDto>(discount);
                return Ok(discountDto);
            }
            catch (Exception ex)
            {
                return StatusCode(
                    500,
                    new
                    {
                        success = false,
                        message = "An error occurred while processing your request",
                    }
                );
            }
        }

        /// <summary>
        /// Get discounts for a specific product
        /// </summary>
        /// <param name="productId">Product ID</param>
        /// <returns>List of discounts for the product</returns>
        [HttpGet("product/{productId}")]
        public async Task<ActionResult<IEnumerable<DiscountDto>>> GetDiscountsByProduct(
            int productId
        )
        {
            try
            {
                if (productId <= 0)
                {
                    return BadRequest(
                        new { success = false, message = "Product ID must be greater than 0" }
                    );
                }

                var discounts = await _discountRepository.GetDiscountsByProductIdAsync(productId);
                var discountDtos = _mapper.Map<IEnumerable<DiscountDto>>(discounts);
                return Ok(discountDtos);
            }
            catch (Exception ex)
            {
                return StatusCode(
                    500,
                    new
                    {
                        success = false,
                        message = "An error occurred while processing your request",
                    }
                );
            }
        }

        /// <summary>
        /// Create a new discount
        /// </summary>
        /// <param name="discountDto">Discount data</param>
        /// <returns>Created discount</returns>
        [HttpPost]
        public async Task<ActionResult<DiscountDto>> CreateDiscount(
            [FromBody] DiscountDto discountDto
        )
        {
            try
            {
                if (discountDto == null)
                {
                    return BadRequest(
                        new { success = false, message = "Discount data is required" }
                    );
                }

                var validationErrors = new List<string>();

                if (discountDto.DiscountPercent <= 0 || discountDto.DiscountPercent > 1)
                {
                    validationErrors.Add("Discount percentage must be between 0 and 1");
                }

                if (discountDto.StartDate >= discountDto.EndDate)
                {
                    validationErrors.Add("Start date must be before end date");
                }

                if (discountDto.EndDate <= DateTime.UtcNow)
                {
                    validationErrors.Add("End date must be in the future");
                }

                if (validationErrors.Any())
                {
                    return BadRequest(
                        new
                        {
                            success = false,
                            message = "Validation failed",
                            errors = validationErrors,
                        }
                    );
                }

                var discount = _mapper.Map<Discount>(discountDto);
                var createdDiscount = await _discountRepository.CreateDiscountAsync(discount);
                var createdDiscountDto = _mapper.Map<DiscountDto>(createdDiscount);

                return CreatedAtAction(
                    nameof(GetDiscount),
                    new { id = createdDiscount.Id },
                    createdDiscountDto
                );
            }
            catch (Exception ex)
            {
                return StatusCode(
                    500,
                    new
                    {
                        success = false,
                        message = "An error occurred while processing your request",
                    }
                );
            }
        }

        /// <summary>
        /// Update an existing discount
        /// </summary>
        /// <param name="id">Discount ID</param>
        /// <param name="discountDto">Updated discount data</param>
        /// <returns>Updated discount</returns>
        [HttpPut("{id}")]
        public async Task<ActionResult<DiscountDto>> UpdateDiscount(
            int id,
            [FromBody] DiscountDto discountDto
        )
        {
            try
            {
                if (id <= 0)
                {
                    return BadRequest(
                        new { success = false, message = "Discount ID must be greater than 0" }
                    );
                }

                if (discountDto == null)
                {
                    return BadRequest(
                        new { success = false, message = "Discount data is required" }
                    );
                }

                var validationErrors = new List<string>();

                if (discountDto.DiscountPercent <= 0 || discountDto.DiscountPercent > 1)
                {
                    validationErrors.Add("Discount percentage must be between 0 and 1");
                }

                if (discountDto.StartDate >= discountDto.EndDate)
                {
                    validationErrors.Add("Start date must be before end date");
                }

                if (validationErrors.Any())
                {
                    return BadRequest(
                        new
                        {
                            success = false,
                            message = "Validation failed",
                            errors = validationErrors,
                        }
                    );
                }

                var discount = _mapper.Map<Discount>(discountDto);
                var updatedDiscount = await _discountRepository.UpdateDiscountAsync(id, discount);

                if (updatedDiscount == null)
                {
                    return NotFound(
                        new { success = false, message = $"Discount with ID {id} not found" }
                    );
                }

                var updatedDiscountDto = _mapper.Map<DiscountDto>(updatedDiscount);
                return Ok(updatedDiscountDto);
            }
            catch (Exception ex)
            {
                return StatusCode(
                    500,
                    new
                    {
                        success = false,
                        message = "An error occurred while processing your request",
                    }
                );
            }
        }

        /// <summary>
        /// Delete a discount
        /// </summary>
        /// <param name="id">Discount ID</param>
        /// <returns>Success status</returns>
        [HttpDelete("{id}")]
        public async Task<ActionResult> DeleteDiscount(int id)
        {
            try
            {
                if (id <= 0)
                {
                    return BadRequest(
                        new { success = false, message = "Discount ID must be greater than 0" }
                    );
                }

                var deleted = await _discountRepository.DeleteDiscountAsync(id);
                if (!deleted)
                {
                    return NotFound(
                        new { success = false, message = $"Discount with ID {id} not found" }
                    );
                }

                return Ok(new { success = true, message = "Discount deleted successfully" });
            }
            catch (Exception ex)
            {
                return StatusCode(
                    500,
                    new
                    {
                        success = false,
                        message = "An error occurred while processing your request",
                    }
                );
            }
        }

        /// <summary>
        /// Add a product to a discount
        /// </summary>
        /// <param name="discountId">Discount ID</param>
        /// <param name="productId">Product ID</param>
        /// <returns>Success status</returns>
        [HttpPost("{discountId}/products/{productId}")]
        public async Task<ActionResult> AddProductToDiscount(int discountId, int productId)
        {
            try
            {
                if (discountId <= 0)
                {
                    return BadRequest(
                        new { success = false, message = "Discount ID must be greater than 0" }
                    );
                }

                if (productId <= 0)
                {
                    return BadRequest(
                        new { success = false, message = "Product ID must be greater than 0" }
                    );
                }

                var success = await _discountRepository.AddProductToDiscountAsync(
                    discountId,
                    productId
                );
                if (!success)
                {
                    return NotFound(
                        new { success = false, message = "Discount or product not found" }
                    );
                }

                return Ok(
                    new { success = true, message = "Product added to discount successfully" }
                );
            }
            catch (Exception ex)
            {
                return StatusCode(
                    500,
                    new
                    {
                        success = false,
                        message = "An error occurred while processing your request",
                    }
                );
            }
        }

        /// <summary>
        /// Remove a product from a discount
        /// </summary>
        /// <param name="discountId">Discount ID</param>
        /// <param name="productId">Product ID</param>
        /// <returns>Success status</returns>
        [HttpDelete("{discountId}/products/{productId}")]
        public async Task<ActionResult> RemoveProductFromDiscount(int discountId, int productId)
        {
            try
            {
                if (discountId <= 0)
                {
                    return BadRequest(
                        new { success = false, message = "Discount ID must be greater than 0" }
                    );
                }

                if (productId <= 0)
                {
                    return BadRequest(
                        new { success = false, message = "Product ID must be greater than 0" }
                    );
                }

                var success = await _discountRepository.RemoveProductFromDiscountAsync(
                    discountId,
                    productId
                );
                if (!success)
                {
                    return NotFound(
                        new { success = false, message = "Discount or product not found" }
                    );
                }

                return Ok(
                    new { success = true, message = "Product removed from discount successfully" }
                );
            }
            catch (Exception ex)
            {
                return StatusCode(
                    500,
                    new
                    {
                        success = false,
                        message = "An error occurred while processing your request",
                    }
                );
            }
        }
    }
}
