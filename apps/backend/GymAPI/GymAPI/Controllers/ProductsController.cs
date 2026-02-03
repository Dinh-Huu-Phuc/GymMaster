using Microsoft.AspNetCore.Mvc;
using GymAPI.DTOs;
using GymAPI.Repositories;
using AutoMapper;
using GymAPI.Services;
using GymAPI.Extensions;
using GymAPI.Models;

namespace GymAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ProductsController : ControllerBase
    {
        private readonly IProductRepository _productRepository;
        private readonly IMapper _mapper;
        private readonly IPricingService _pricingService;

        public ProductsController(IProductRepository productRepository, IMapper mapper, IPricingService pricingService)
        {
            _productRepository = productRepository;
            _mapper = mapper;
            _pricingService = pricingService;
        }

        /// <summary>
        /// Get products with filtering, sorting, and pagination
        /// </summary>
        /// <param name="parameters">Query parameters for filtering, sorting, and pagination</param>
        /// <returns>Paginated list of products</returns>
        [HttpGet]
        public async Task<ActionResult<PagedResult<ProductDto>>> GetProducts([FromQuery] ProductQueryParameters parameters)
        {
            // Manual validation for query parameters
            var validationErrors = new List<string>();

            if (parameters.PageIndex <= 0)
            {
                validationErrors.Add("PageIndex must be greater than 0");
            }

            if (parameters.PageSize <= 0 || parameters.PageSize > 100)
            {
                validationErrors.Add("PageSize must be between 1 and 100");
            }

            if (parameters.CategoryId.HasValue && parameters.CategoryId.Value <= 0)
            {
                validationErrors.Add("CategoryId must be greater than 0");
            }

            if (!string.IsNullOrEmpty(parameters.SortBy))
            {
                var validSortValues = new[] { "name", "price_asc", "price_desc", "rating" };
                if (!validSortValues.Contains(parameters.SortBy))
                {
                    validationErrors.Add("SortBy must be one of: name, price_asc, price_desc, rating");
                }
            }

            if (validationErrors.Any())
            {
                return BadRequest(new 
                { 
                    success = false,
                    message = "Validation failed", 
                    errors = validationErrors 
                });
            }

            try
            {
                // Get products from repository
                var pagedProducts = await _productRepository.GetProductsAsync(parameters);

                // Map to DTOs using extension method that calculates pricing
                var productDtos = pagedProducts.Items.ToProductDtos(_mapper, _pricingService);

                // Create paginated result
                var result = new PagedResult<ProductDto>
                {
                    Items = productDtos,
                    TotalCount = pagedProducts.TotalCount,
                    PageIndex = pagedProducts.PageIndex,
                    PageSize = pagedProducts.PageSize,
                    TotalPages = pagedProducts.TotalPages,
                    HasPreviousPage = pagedProducts.HasPreviousPage,
                    HasNextPage = pagedProducts.HasNextPage
                };

                return Ok(result);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { success = false, message = ex.Message });
            }
            catch (Exception ex)
            {
                // Log the exception (in a real application)
                return StatusCode(500, new { success = false, message = "An error occurred while processing your request" });
            }
        }

        /// <summary>
        /// Get a specific product by ID
        /// </summary>
        /// <param name="id">Product ID</param>
        /// <returns>Product details</returns>
        [HttpGet("{id}")]
        public async Task<ActionResult<ProductDto>> GetProduct(int id)
        {
            try
            {
                if (id <= 0)
                {
                    return BadRequest(new { success = false, message = "Product ID must be greater than 0" });
                }

                var product = await _productRepository.GetProductByIdAsync(id);

                if (product == null)
                {
                    return NotFound(new { success = false, message = $"Product with ID {id} not found" });
                }

                var productDto = product.ToProductDto(_mapper, _pricingService);
                return Ok(productDto);
            }
            catch (Exception ex)
            {
                // Log the exception (in a real application)
                return StatusCode(500, new { success = false, message = "An error occurred while processing your request" });
            }
        }

        /// <summary>
        /// Get products by category
        /// </summary>
        /// <param name="categoryId">Category ID</param>
        /// <returns>List of products in the category</returns>
        [HttpGet("category/{categoryId}")]
        public async Task<ActionResult<IEnumerable<ProductDto>>> GetProductsByCategory(int categoryId)
        {
            try
            {
                if (categoryId <= 0)
                {
                    return BadRequest(new { success = false, message = "Category ID must be greater than 0" });
                }

                var products = await _productRepository.GetProductsByCategoryAsync(categoryId);
                var productDtos = products.ToProductDtos(_mapper, _pricingService);

                return Ok(productDtos);
            }
            catch (Exception ex)
            {
                // Log the exception (in a real application)
                return StatusCode(500, new { success = false, message = "An error occurred while processing your request" });
            }
        }

        /// <summary>
        /// Create a new product
        /// </summary>
        /// <param name="createProductDto">Product creation data</param>
        /// <returns>Created product</returns>
        [HttpPost]
        public async Task<ActionResult<ProductDto>> CreateProduct([FromBody] CreateProductDto createProductDto)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest(ModelState);
                }

                var product = _mapper.Map<Product>(createProductDto);
                var createdProduct = await _productRepository.CreateProductAsync(product);
                var productDto = createdProduct.ToProductDto(_mapper, _pricingService);

                return CreatedAtAction(nameof(GetProduct), new { id = createdProduct.Id }, productDto);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = "An error occurred while creating the product" });
            }
        }

        /// <summary>
        /// Update an existing product
        /// </summary>
        /// <param name="id">Product ID</param>
        /// <param name="updateProductDto">Product update data</param>
        /// <returns>Updated product</returns>
        [HttpPut("{id}")]
        public async Task<ActionResult<ProductDto>> UpdateProduct(int id, [FromBody] UpdateProductDto updateProductDto)
        {
            try
            {
                if (id <= 0)
                {
                    return BadRequest(new { success = false, message = "Product ID must be greater than 0" });
                }

                if (!ModelState.IsValid)
                {
                    return BadRequest(ModelState);
                }

                var existingProduct = await _productRepository.GetProductByIdAsync(id);
                if (existingProduct == null)
                {
                    return NotFound(new { success = false, message = $"Product with ID {id} not found" });
                }

                _mapper.Map(updateProductDto, existingProduct);
                var updatedProduct = await _productRepository.UpdateProductAsync(existingProduct);
                var productDto = updatedProduct.ToProductDto(_mapper, _pricingService);

                return Ok(productDto);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = "An error occurred while updating the product" });
            }
        }

        /// <summary>
        /// Delete a product
        /// </summary>
        /// <param name="id">Product ID</param>
        /// <returns>Success message</returns>
        [HttpDelete("{id}")]
        public async Task<ActionResult> DeleteProduct(int id)
        {
            try
            {
                if (id <= 0)
                {
                    return BadRequest(new { success = false, message = "Product ID must be greater than 0" });
                }

                var existingProduct = await _productRepository.GetProductByIdAsync(id);
                if (existingProduct == null)
                {
                    return NotFound(new { success = false, message = $"Product with ID {id} not found" });
                }

                await _productRepository.DeleteProductAsync(id);
                return Ok(new { success = true, message = "Product deleted successfully" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = "An error occurred while deleting the product" });
            }
        }
    }
}