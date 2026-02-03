using System.Security.Claims;
using GymAPI.DTOs;
using GymAPI.Models;
using GymAPI.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GymAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class CartController : ControllerBase
    {
        private readonly ICartRepository _cartRepository;
        private readonly IProductRepository _productRepository;

        public CartController(ICartRepository cartRepository, IProductRepository productRepository)
        {
            _cartRepository = cartRepository;
            _productRepository = productRepository;
        }

        private int GetUserId()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            return int.Parse(userIdClaim ?? "0");
        }

        // GET: api/cart
        [HttpGet]
        public async Task<ActionResult<CartDto>> GetCart()
        {
            try
            {
                var userId = GetUserId();
                if (userId == 0)
                {
                    return Unauthorized(new { message = "User not authenticated" });
                }

                var cart = await _cartRepository.GetCartByUserIdAsync(userId);

                if (cart == null)
                {
                    // Create new cart if doesn't exist
                    cart = await _cartRepository.CreateCartAsync(userId);
                }

                var cartDto = new CartDto
                {
                    CartId = cart.CartId,
                    UserId = cart.UserId,
                    Items = cart
                        .CartItems.Select(ci =>
                        {
                            var basePrice = ci.Product.BasePrice;
                            var discount = ci.Product.Discounts.FirstOrDefault();
                            var discountPrice =
                                discount != null
                                    ? basePrice * (1 - (decimal)discount.DiscountPercent)
                                    : (decimal?)null;
                            var finalPrice = discountPrice ?? basePrice;

                            return new CartItemDto
                            {
                                CartItemId = ci.CartItemId,
                                ProductId = ci.ProductId,
                                ProductName = ci.Product.Name,
                                ProductImage = ci.Product.ImageUrl ?? "",
                                Category = ci.Product.Category?.Name ?? "",
                                Price = basePrice,
                                DiscountPrice = discountPrice,
                                FinalPrice = finalPrice,
                                Quantity = ci.Quantity,
                                Subtotal = finalPrice * ci.Quantity,
                            };
                        })
                        .ToList(),
                };

                cartDto.TotalAmount = cartDto.Items.Sum(i => i.Subtotal);
                cartDto.TotalItems = cartDto.Items.Sum(i => i.Quantity);

                return Ok(cartDto);
            }
            catch (Exception ex)
            {
                return StatusCode(
                    500,
                    new { message = "Error retrieving cart", error = ex.Message }
                );
            }
        }

        // POST: api/cart/add
        [HttpPost("add")]
        public async Task<ActionResult<CartDto>> AddToCart([FromBody] AddToCartDto dto)
        {
            try
            {
                var userId = GetUserId();
                if (userId == 0)
                {
                    return Unauthorized(new { message = "User not authenticated" });
                }

                // Check if product exists
                var product = await _productRepository.GetProductByIdAsync(dto.ProductId);
                if (product == null)
                {
                    return NotFound(new { message = "Product not found" });
                }

                // Get or create cart
                var cart = await _cartRepository.GetCartByUserIdAsync(userId);
                if (cart == null)
                {
                    cart = await _cartRepository.CreateCartAsync(userId);
                }

                // Check if item already in cart
                var existingItem = await _cartRepository.GetCartItemAsync(
                    cart.CartId,
                    dto.ProductId
                );

                if (existingItem != null)
                {
                    // Update quantity
                    existingItem.Quantity += dto.Quantity;
                    await _cartRepository.UpdateCartItemAsync(existingItem);
                }
                else
                {
                    // Add new item
                    var cartItem = new CartItem
                    {
                        CartId = cart.CartId,
                        ProductId = dto.ProductId,
                        Quantity = dto.Quantity,
                        AddedAt = DateTime.UtcNow,
                    };
                    await _cartRepository.AddCartItemAsync(cartItem);
                }

                // Update cart timestamp
                cart.UpdatedAt = DateTime.UtcNow;

                // Return updated cart
                return await GetCart();
            }
            catch (Exception ex)
            {
                return StatusCode(
                    500,
                    new { message = "Error adding to cart", error = ex.Message }
                );
            }
        }

        // PUT: api/cart/update/{cartItemId}
        [HttpPut("update/{cartItemId}")]
        public async Task<ActionResult<CartDto>> UpdateCartItem(
            int cartItemId,
            [FromBody] UpdateCartItemDto dto
        )
        {
            try
            {
                var userId = GetUserId();
                if (userId == 0)
                {
                    return Unauthorized(new { message = "User not authenticated" });
                }

                var cart = await _cartRepository.GetCartByUserIdAsync(userId);
                if (cart == null)
                {
                    return NotFound(new { message = "Cart not found" });
                }

                var cartItem = cart.CartItems.FirstOrDefault(ci => ci.CartItemId == cartItemId);
                if (cartItem == null)
                {
                    return NotFound(new { message = "Cart item not found" });
                }

                if (dto.Quantity <= 0)
                {
                    await _cartRepository.DeleteCartItemAsync(cartItemId);
                }
                else
                {
                    cartItem.Quantity = dto.Quantity;
                    await _cartRepository.UpdateCartItemAsync(cartItem);
                }

                cart.UpdatedAt = DateTime.UtcNow;

                return await GetCart();
            }
            catch (Exception ex)
            {
                return StatusCode(
                    500,
                    new { message = "Error updating cart item", error = ex.Message }
                );
            }
        }

        // DELETE: api/cart/remove/{cartItemId}
        [HttpDelete("remove/{cartItemId}")]
        public async Task<ActionResult<CartDto>> RemoveFromCart(int cartItemId)
        {
            try
            {
                var userId = GetUserId();
                if (userId == 0)
                {
                    return Unauthorized(new { message = "User not authenticated" });
                }

                var cart = await _cartRepository.GetCartByUserIdAsync(userId);
                if (cart == null)
                {
                    return NotFound(new { message = "Cart not found" });
                }

                var cartItem = cart.CartItems.FirstOrDefault(ci => ci.CartItemId == cartItemId);
                if (cartItem == null)
                {
                    return NotFound(new { message = "Cart item not found" });
                }

                await _cartRepository.DeleteCartItemAsync(cartItemId);
                cart.UpdatedAt = DateTime.UtcNow;

                return await GetCart();
            }
            catch (Exception ex)
            {
                return StatusCode(
                    500,
                    new { message = "Error removing from cart", error = ex.Message }
                );
            }
        }

        // DELETE: api/cart/clear
        [HttpDelete("clear")]
        public async Task<ActionResult> ClearCart()
        {
            try
            {
                var userId = GetUserId();
                if (userId == 0)
                {
                    return Unauthorized(new { message = "User not authenticated" });
                }

                var cart = await _cartRepository.GetCartByUserIdAsync(userId);
                if (cart == null)
                {
                    return NotFound(new { message = "Cart not found" });
                }

                await _cartRepository.ClearCartAsync(cart.CartId);
                cart.UpdatedAt = DateTime.UtcNow;

                return Ok(new { message = "Cart cleared successfully" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Error clearing cart", error = ex.Message });
            }
        }
    }
}
