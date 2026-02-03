using GymAPI.Services;
using Microsoft.AspNetCore.Mvc;

namespace GymAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class PaymentController : ControllerBase
    {
        private readonly IPaymentService _paymentService;
        private readonly IConfiguration _configuration;

        public PaymentController(IPaymentService paymentService, IConfiguration configuration)
        {
            _paymentService = paymentService;
            _configuration = configuration;
        }

        [HttpPost("vnpay")]
        public ActionResult<object> CreateVNPayPayment([FromBody] PaymentRequestDto request)
        {
            try
            {
                var returnUrl = $"{request.ReturnUrl}?orderId={request.OrderId}";
                var orderInfo = $"Thanh toan don hang #{request.OrderId}";

                var paymentUrl = _paymentService.CreateVNPayPaymentUrl(
                    request.OrderId,
                    request.Amount,
                    orderInfo,
                    returnUrl
                );

                return Ok(new { paymentUrl });
            }
            catch (Exception ex)
            {
                return StatusCode(
                    500,
                    new { message = "Error creating VNPay payment", error = ex.Message }
                );
            }
        }

        [HttpPost("momo")]
        public async Task<ActionResult<object>> CreateMomoPayment(
            [FromBody] PaymentRequestDto request
        )
        {
            try
            {
                var returnUrl = $"{request.ReturnUrl}?orderId={request.OrderId}";
                var orderInfo = $"Thanh toan don hang #{request.OrderId}";

                var paymentUrl = await _paymentService.CreateMomoPaymentUrl(
                    request.OrderId,
                    request.Amount,
                    orderInfo,
                    returnUrl
                );

                return Ok(new { paymentUrl });
            }
            catch (Exception ex)
            {
                return StatusCode(
                    500,
                    new { message = "Error creating Momo payment", error = ex.Message }
                );
            }
        }

        [HttpGet("vnpay/callback")]
        public ActionResult VNPayCallback()
        {
            try
            {
                var queryParams = Request.Query.ToDictionary(x => x.Key, x => x.Value.ToString());
                var isValid = _paymentService.VerifyVNPayCallback(queryParams);

                if (isValid)
                {
                    var orderId = queryParams.GetValueOrDefault("vnp_TxnRef", "");
                    var responseCode = queryParams.GetValueOrDefault("vnp_ResponseCode", "");

                    if (responseCode == "00")
                    {
                        // Payment successful
                        return Redirect($"/order-success?orderId={orderId}&status=success");
                    }
                    else
                    {
                        // Payment failed
                        return Redirect($"/order-success?orderId={orderId}&status=failed");
                    }
                }

                return BadRequest(new { message = "Invalid signature" });
            }
            catch (Exception ex)
            {
                return StatusCode(
                    500,
                    new { message = "Error processing VNPay callback", error = ex.Message }
                );
            }
        }

        [HttpGet("momo/callback")]
        public ActionResult MomoCallback()
        {
            try
            {
                var queryParams = Request.Query.ToDictionary(x => x.Key, x => x.Value.ToString());
                var isValid = _paymentService.VerifyMomoCallback(queryParams);

                if (isValid)
                {
                    var orderId = queryParams.GetValueOrDefault("orderId", "");
                    var resultCode = queryParams.GetValueOrDefault("resultCode", "");

                    if (resultCode == "0")
                    {
                        // Payment successful
                        return Redirect($"/order-success?orderId={orderId}&status=success");
                    }
                    else
                    {
                        // Payment failed
                        return Redirect($"/order-success?orderId={orderId}&status=failed");
                    }
                }

                return BadRequest(new { message = "Invalid signature" });
            }
            catch (Exception ex)
            {
                return StatusCode(
                    500,
                    new { message = "Error processing Momo callback", error = ex.Message }
                );
            }
        }
    }

    public class PaymentRequestDto
    {
        public int OrderId { get; set; }
        public decimal Amount { get; set; }
        public string ReturnUrl { get; set; } = string.Empty;
    }
}
