using Microsoft.AspNetCore.Mvc;
using GymAPI.DTOs;
using GymAPI.Repositories;
using GymAPI.Models;
using AutoMapper;

namespace GymAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ProductVariantsController : ControllerBase
    {
        private readonly IProductVariantRepository _variantRepository;
        private readonly IMapper _mapper;

        public ProductVariantsController(IProductVariantRepository variantRepository, IMapper mapper)
        {
            _variantRepository = variantRepository;
            _mapper = mapper;
        }

        /// <summary>
        /// Get all product variants
        /// </summary>
        /// <returns>List of all product variants</returns>
        [HttpGet]
        public async Task<ActionResult<IEnumerable<ProductVariantDto>>> GetVariants()
        {
            try
            {
                var variants = await _variantRepository.GetAllVariantsAsync();
                var variantDtos = _mapper.Map<IEnumerable<ProductVariantDto>>(variants);
                return Ok(variantDtos);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = "An error occurred while processing your request" });
            }
        }

        /// <summary>
        /// Get variants that are in stock
        /// </summary>
        /// <returns>List of in-stock variants</returns>
        [HttpGet("in-stock")]
        public async Task<ActionResult<IEnumerable<ProductVariantDto>>> GetInStockVariants()
        {
            try
            {
                var variants = await _variantRepository.GetInStockVariantsAsync();
                var variantDtos = _mapper.Map<IEnumerable<ProductVariantDto>>(variants);
                return Ok(variantDtos);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = "An error occurred while processing your request" });
            }
        }

        /// <summary>
        /// Get a specific variant by ID
        /// </summary>
        /// <param name="id">Variant ID</param>
        /// <returns>Variant details</returns>
        [HttpGet("{id}")]
        public async Task<ActionResult<ProductVariantDto>> GetVariant(int id)
        {
            try
            {
                if (id <= 0)
                {
                    return BadRequest(new { success = false, message = "Variant ID must be greater than 0" });
                }

                var variant = await _variantRepository.GetVariantByIdAsync(id);
                if (variant == null)
                {
                    return NotFound(new { success = false, message = $"Variant with ID {id} not found" });
                }

                var variantDto = _mapper.Map<ProductVariantDto>(variant);
                return Ok(variantDto);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = "An error occurred while processing your request" });
            }
        }

        /// <summary>
        /// Get variants for a specific product
        /// </summary>
        /// <param name="productId">Product ID</param>
        /// <returns>List of variants for the product</returns>
        [HttpGet("product/{productId}")]
        public async Task<ActionResult<IEnumerable<ProductVariantDto>>> GetVariantsByProduct(int productId)
        {
            try
            {
                if (productId <= 0)
                {
                    return BadRequest(new { success = false, message = "Product ID must be greater than 0" });
                }

                var variants = await _variantRepository.GetVariantsByProductIdAsync(productId);
                var variantDtos = _mapper.Map<IEnumerable<ProductVariantDto>>(variants);
                return Ok(variantDtos);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = "An error occurred while processing your request" });
            }
        }

        /// <summary>
        /// Get variants by size
        /// </summary>
        /// <param name="size">Size</param>
        /// <returns>List of variants with the specified size</returns>
        [HttpGet("size/{size}")]
        public async Task<ActionResult<IEnumerable<ProductVariantDto>>> GetVariantsBySize(string size)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(size))
                {
                    return BadRequest(new { success = false, message = "Size cannot be empty" });
                }

                var variants = await _variantRepository.GetVariantsBySizeAsync(size);
                var variantDtos = _mapper.Map<IEnumerable<ProductVariantDto>>(variants);
                return Ok(variantDtos);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = "An error occurred while processing your request" });
            }
        }

        /// <summary>
        /// Get variants by color
        /// </summary>
        /// <param name="color">Color</param>
        /// <returns>List of variants with the specified color</returns>
        [HttpGet("color/{color}")]
        public async Task<ActionResult<IEnumerable<ProductVariantDto>>> GetVariantsByColor(string color)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(color))
                {
                    return BadRequest(new { success = false, message = "Color cannot be empty" });
                }

                var variants = await _variantRepository.GetVariantsByColorAsync(color);
                var variantDtos = _mapper.Map<IEnumerable<ProductVariantDto>>(variants);
                return Ok(variantDtos);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = "An error occurred while processing your request" });
            }
        }

        /// <summary>
        /// Create a new product variant
        /// </summary>
        /// <param name="variantDto">Variant data</param>
        /// <returns>Created variant</returns>
        [HttpPost]
        public async Task<ActionResult<ProductVariantDto>> CreateVariant([FromBody] ProductVariantDto variantDto)
        {
            try
            {
                if (variantDto == null)
                {
                    return BadRequest(new { success = false, message = "Variant data is required" });
                }

                var validationErrors = new List<string>();

                if (string.IsNullOrWhiteSpace(variantDto.Size))
                {
                    validationErrors.Add("Size is required");
                }

                if (string.IsNullOrWhiteSpace(variantDto.Color))
                {
                    validationErrors.Add("Color is required");
                }

                if (variantDto.StockQuantity < 0)
                {
                    validationErrors.Add("Stock quantity cannot be negative");
                }

                if (validationErrors.Any())
                {
                    return BadRequest(new { success = false, message = "Validation failed", errors = validationErrors });
                }

                var variant = _mapper.Map<ProductVariant>(variantDto);
                var createdVariant = await _variantRepository.CreateVariantAsync(variant);
                var createdVariantDto = _mapper.Map<ProductVariantDto>(createdVariant);

                return CreatedAtAction(nameof(GetVariant), new { id = createdVariant.Id }, createdVariantDto);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = "An error occurred while processing your request" });
            }
        }

        /// <summary>
        /// Update an existing product variant
        /// </summary>
        /// <param name="id">Variant ID</param>
        /// <param name="variantDto">Updated variant data</param>
        /// <returns>Updated variant</returns>
        [HttpPut("{id}")]
        public async Task<ActionResult<ProductVariantDto>> UpdateVariant(int id, [FromBody] ProductVariantDto variantDto)
        {
            try
            {
                if (id <= 0)
                {
                    return BadRequest(new { success = false, message = "Variant ID must be greater than 0" });
                }

                if (variantDto == null)
                {
                    return BadRequest(new { success = false, message = "Variant data is required" });
                }

                var validationErrors = new List<string>();

                if (string.IsNullOrWhiteSpace(variantDto.Size))
                {
                    validationErrors.Add("Size is required");
                }

                if (string.IsNullOrWhiteSpace(variantDto.Color))
                {
                    validationErrors.Add("Color is required");
                }

                if (variantDto.StockQuantity < 0)
                {
                    validationErrors.Add("Stock quantity cannot be negative");
                }

                if (validationErrors.Any())
                {
                    return BadRequest(new { success = false, message = "Validation failed", errors = validationErrors });
                }

                var variant = _mapper.Map<ProductVariant>(variantDto);
                var updatedVariant = await _variantRepository.UpdateVariantAsync(id, variant);

                if (updatedVariant == null)
                {
                    return NotFound(new { success = false, message = $"Variant with ID {id} not found" });
                }

                var updatedVariantDto = _mapper.Map<ProductVariantDto>(updatedVariant);
                return Ok(updatedVariantDto);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = "An error occurred while processing your request" });
            }
        }

        /// <summary>
        /// Delete a product variant
        /// </summary>
        /// <param name="id">Variant ID</param>
        /// <returns>Success status</returns>
        [HttpDelete("{id}")]
        public async Task<ActionResult> DeleteVariant(int id)
        {
            try
            {
                if (id <= 0)
                {
                    return BadRequest(new { success = false, message = "Variant ID must be greater than 0" });
                }

                var deleted = await _variantRepository.DeleteVariantAsync(id);
                if (!deleted)
                {
                    return NotFound(new { success = false, message = $"Variant with ID {id} not found" });
                }

                return Ok(new { success = true, message = "Variant deleted successfully" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = "An error occurred while processing your request" });
            }
        }

        /// <summary>
        /// Update stock quantity for a variant
        /// </summary>
        /// <param name="id">Variant ID</param>
        /// <param name="quantity">New stock quantity</param>
        /// <returns>Success status</returns>
        [HttpPatch("{id}/stock")]
        public async Task<ActionResult> UpdateStock(int id, [FromBody] int quantity)
        {
            try
            {
                if (id <= 0)
                {
                    return BadRequest(new { success = false, message = "Variant ID must be greater than 0" });
                }

                if (quantity < 0)
                {
                    return BadRequest(new { success = false, message = "Stock quantity cannot be negative" });
                }

                var success = await _variantRepository.UpdateStockQuantityAsync(id, quantity);
                if (!success)
                {
                    return NotFound(new { success = false, message = $"Variant with ID {id} not found" });
                }

                return Ok(new { success = true, message = "Stock quantity updated successfully" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = "An error occurred while processing your request" });
            }
        }
    }
}