using System.Security.Claims;
using GymAPI.DTOs;
using GymAPI.Models;
using GymAPI.Repositories;
using GymAPI.Services;
using Microsoft.AspNetCore.Mvc;

namespace GymAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class OrdersController : ControllerBase
    {
        private readonly IOrderRepository _orderRepository;
        private readonly IProductRepository _productRepository;
        private readonly INotificationService _notificationService;

        public OrdersController(
            IOrderRepository orderRepository,
            IProductRepository productRepository,
            INotificationService notificationService
        )
        {
            _orderRepository = orderRepository;
            _productRepository = productRepository;
            _notificationService = notificationService;
        }

        private int? GetCurrentUserId()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (int.TryParse(userIdClaim, out var userId))
            {
                return userId;
            }
            return null;
        }

        [HttpPost]
        public async Task<ActionResult<OrderResponseDto>> CreateOrder([FromBody] CreateOrderDto dto)
        {
            try
            {
                // Get current user ID from JWT token
                var userId = GetCurrentUserId();

                // Calculate total and create order items
                decimal totalAmount = 0;
                var orderItems = new List<OrderItem>();

                foreach (var item in dto.Items)
                {
                    var product = await _productRepository.GetProductByIdAsync(item.ProductId);
                    if (product == null)
                        return BadRequest($"Product with ID {item.ProductId} not found");

                    var orderItem = new OrderItem
                    {
                        ProductId = item.ProductId,
                        Quantity = item.Quantity,
                        Price = product.BasePrice,
                    };

                    orderItems.Add(orderItem);
                    totalAmount += product.BasePrice * item.Quantity;
                }

                // Create order with UserId
                var order = new Order
                {
                    UserId = userId, // Set UserId from authenticated user
                    CustomerName = dto.CustomerName,
                    CustomerPhone = dto.CustomerPhone,
                    ShippingAddress = dto.ShippingAddress,
                    TotalAmount = totalAmount,
                    PaymentMethod = dto.PaymentMethod,
                    Status = "Pending",
                    OrderItems = orderItems,
                    CreatedAt = DateTime.UtcNow,
                };

                var createdOrder = await _orderRepository.CreateOrderAsync(order);

                // ✅ Send notification to admins about new order
                if (userId.HasValue)
                {
                    Console.WriteLine(
                        $"🔔 [OrdersController] Creating order notification for OrderId={createdOrder.OrderId}, UserId={userId.Value}"
                    );
                    try
                    {
                        await _notificationService.CreateOrderNotificationAsync(
                            createdOrder.OrderId,
                            userId.Value
                        );
                        Console.WriteLine(
                            $"✅ [OrdersController] Order notification created successfully"
                        );
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine(
                            $"❌ [OrdersController] Error creating order notification: {ex.Message}"
                        );
                    }
                }

                // Map to response
                var response = new OrderResponseDto
                {
                    OrderId = createdOrder.OrderId,
                    UserId = createdOrder.UserId,
                    CustomerName = createdOrder.CustomerName,
                    CustomerPhone = createdOrder.CustomerPhone,
                    ShippingAddress = createdOrder.ShippingAddress,
                    TotalAmount = createdOrder.TotalAmount,
                    PaymentMethod = createdOrder.PaymentMethod,
                    Status = createdOrder.Status,
                    CreatedAt = createdOrder.CreatedAt,
                    Items = createdOrder
                        .OrderItems.Select(oi => new OrderItemResponseDto
                        {
                            ProductId = oi.ProductId,
                            ProductName = oi.Product?.Name ?? "",
                            Quantity = oi.Quantity,
                            Price = oi.Price,
                            Subtotal = oi.Price * oi.Quantity,
                        })
                        .ToList(),
                };

                return Ok(response);
            }
            catch (Exception ex)
            {
                return StatusCode(
                    500,
                    new { message = "Error creating order", error = ex.Message }
                );
            }
        }

        [HttpPost("guest")]
        public async Task<ActionResult<OrderResponseDto>> CreateGuestOrder(
            [FromBody] CreateOrderDto dto
        )
        {
            try
            {
                // Calculate total and create order items
                decimal totalAmount = 0;
                var orderItems = new List<OrderItem>();

                foreach (var item in dto.Items)
                {
                    var product = await _productRepository.GetProductByIdAsync(item.ProductId);
                    if (product == null)
                        return BadRequest($"Product with ID {item.ProductId} not found");

                    var orderItem = new OrderItem
                    {
                        ProductId = item.ProductId,
                        Quantity = item.Quantity,
                        Price = product.BasePrice,
                    };

                    orderItems.Add(orderItem);
                    totalAmount += product.BasePrice * item.Quantity;
                }

                // Create guest order
                var order = new Order
                {
                    CustomerName = dto.CustomerName,
                    CustomerPhone = dto.CustomerPhone,
                    ShippingAddress = dto.ShippingAddress,
                    TotalAmount = totalAmount,
                    PaymentMethod = dto.PaymentMethod,
                    Status = "Pending",
                    OrderItems = orderItems,
                    CreatedAt = DateTime.UtcNow,
                };

                var createdOrder = await _orderRepository.CreateOrderAsync(order);

                // Map to response
                var response = new OrderResponseDto
                {
                    OrderId = createdOrder.OrderId,
                    CustomerName = createdOrder.CustomerName,
                    CustomerPhone = createdOrder.CustomerPhone,
                    ShippingAddress = createdOrder.ShippingAddress,
                    TotalAmount = createdOrder.TotalAmount,
                    PaymentMethod = createdOrder.PaymentMethod,
                    Status = createdOrder.Status,
                    CreatedAt = createdOrder.CreatedAt,
                    Items = createdOrder
                        .OrderItems.Select(oi => new OrderItemResponseDto
                        {
                            ProductId = oi.ProductId,
                            ProductName = oi.Product?.Name ?? "",
                            Quantity = oi.Quantity,
                            Price = oi.Price,
                            Subtotal = oi.Price * oi.Quantity,
                        })
                        .ToList(),
                };

                return Ok(response);
            }
            catch (Exception ex)
            {
                return StatusCode(
                    500,
                    new { message = "Error creating guest order", error = ex.Message }
                );
            }
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<OrderResponseDto>> GetOrder(int id)
        {
            try
            {
                var order = await _orderRepository.GetOrderByIdAsync(id);
                if (order == null)
                    return NotFound(new { message = "Order not found" });

                var response = new OrderResponseDto
                {
                    OrderId = order.OrderId,
                    UserId = order.UserId,
                    CustomerName = order.CustomerName,
                    CustomerPhone = order.CustomerPhone,
                    ShippingAddress = order.ShippingAddress,
                    TotalAmount = order.TotalAmount,
                    PaymentMethod = order.PaymentMethod,
                    Status = order.Status,
                    CreatedAt = order.CreatedAt,
                    Items = order
                        .OrderItems.Select(oi => new OrderItemResponseDto
                        {
                            ProductId = oi.ProductId,
                            ProductName = oi.Product?.Name ?? "",
                            Quantity = oi.Quantity,
                            Price = oi.Price,
                            Subtotal = oi.Price * oi.Quantity,
                        })
                        .ToList(),
                };

                return Ok(response);
            }
            catch (Exception ex)
            {
                return StatusCode(
                    500,
                    new { message = "Error retrieving order", error = ex.Message }
                );
            }
        }

        [HttpGet]
        public async Task<ActionResult<List<OrderResponseDto>>> GetAllOrders()
        {
            try
            {
                var orders = await _orderRepository.GetAllOrdersAsync();

                var response = orders
                    .Select(order => new OrderResponseDto
                    {
                        OrderId = order.OrderId,
                        UserId = order.UserId,
                        CustomerName = order.CustomerName,
                        CustomerPhone = order.CustomerPhone,
                        ShippingAddress = order.ShippingAddress,
                        TotalAmount = order.TotalAmount,
                        PaymentMethod = order.PaymentMethod,
                        Status = order.Status,
                        CreatedAt = order.CreatedAt,
                        Items = order
                            .OrderItems.Select(oi => new OrderItemResponseDto
                            {
                                ProductId = oi.ProductId,
                                ProductName = oi.Product?.Name ?? "",
                                Quantity = oi.Quantity,
                                Price = oi.Price,
                                Subtotal = oi.Price * oi.Quantity,
                            })
                            .ToList(),
                    })
                    .ToList();

                return Ok(response);
            }
            catch (Exception ex)
            {
                return StatusCode(
                    500,
                    new { message = "Error retrieving orders", error = ex.Message }
                );
            }
        }

        [HttpGet("my-orders")]
        public async Task<ActionResult<List<OrderResponseDto>>> GetMyOrders()
        {
            try
            {
                // Get current user ID from JWT token
                var userId = GetCurrentUserId();

                if (userId == null)
                {
                    return Unauthorized(new { message = "User not authenticated" });
                }

                // Get all orders
                var allOrders = await _orderRepository.GetAllOrdersAsync();

                // Filter orders by current user ID
                var userOrders = allOrders.Where(o => o.UserId == userId).ToList();

                var response = userOrders
                    .Select(order => new OrderResponseDto
                    {
                        OrderId = order.OrderId,
                        UserId = order.UserId,
                        CustomerName = order.CustomerName,
                        CustomerPhone = order.CustomerPhone,
                        ShippingAddress = order.ShippingAddress,
                        TotalAmount = order.TotalAmount,
                        PaymentMethod = order.PaymentMethod,
                        Status = order.Status,
                        CreatedAt = order.CreatedAt,
                        Items = order
                            .OrderItems.Select(oi => new OrderItemResponseDto
                            {
                                ProductId = oi.ProductId,
                                ProductName = oi.Product?.Name ?? "",
                                Quantity = oi.Quantity,
                                Price = oi.Price,
                                Subtotal = oi.Price * oi.Quantity,
                            })
                            .ToList(),
                    })
                    .ToList();

                return Ok(response);
            }
            catch (Exception ex)
            {
                return StatusCode(
                    500,
                    new { message = "Error retrieving user orders", error = ex.Message }
                );
            }
        }

        [HttpPut("{id}/status")]
        public async Task<ActionResult<OrderResponseDto>> UpdateOrderStatus(
            int id,
            [FromBody] string status
        )
        {
            try
            {
                var order = await _orderRepository.UpdateOrderStatusAsync(id, status);

                var response = new OrderResponseDto
                {
                    OrderId = order.OrderId,
                    UserId = order.UserId,
                    CustomerName = order.CustomerName,
                    CustomerPhone = order.CustomerPhone,
                    ShippingAddress = order.ShippingAddress,
                    TotalAmount = order.TotalAmount,
                    PaymentMethod = order.PaymentMethod,
                    Status = order.Status,
                    CreatedAt = order.CreatedAt,
                };

                return Ok(response);
            }
            catch (Exception ex)
            {
                return StatusCode(
                    500,
                    new { message = "Error updating order status", error = ex.Message }
                );
            }
        }
    }
}
