using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Web;

namespace GymAPI.Services
{
    public class PaymentService : IPaymentService
    {
        private readonly IConfiguration _configuration;
        private readonly HttpClient _httpClient;

        // VNPay Config - Real credentials (Updated)
        private readonly string _vnpTmnCode = "AK3D9PL7";
        private readonly string _vnpHashSecret = "LJ5GL05D859MQH9V6YT5AR3BSEIJ8BXI";
        private readonly string _vnpUrl = "https://sandbox.vnpayment.vn/paymentv2/vpcpay.html";

        // Momo Config
        private readonly string _momoPartnerCode = "MOMO";
        private readonly string _momoAccessKey = "F8BBA842ECF85";
        private readonly string _momoSecretKey = "K951B6PE1waDMi640xX08PD3vg6EkVlz";
        private readonly string _momoEndpoint = "https://test-payment.momo.vn/v2/gateway/api/create";

        public PaymentService(IConfiguration configuration, HttpClient httpClient)
        {
            _configuration = configuration;
            _httpClient = httpClient;
        }

        public string CreateVNPayPaymentUrl(int orderId, decimal amount, string orderInfo, string returnUrl)
        {
            var vnpay = new VNPayLibrary();

            // VNPay required parameters - theo docs chính thức
            vnpay.AddRequestData("vnp_Version", "2.1.0");
            vnpay.AddRequestData("vnp_Command", "pay");
            vnpay.AddRequestData("vnp_TmnCode", _vnpTmnCode.Trim());
            vnpay.AddRequestData("vnp_Amount", ((long)(amount * 100)).ToString());
            vnpay.AddRequestData("vnp_CreateDate", DateTime.Now.ToString("yyyyMMddHHmmss"));
            vnpay.AddRequestData("vnp_CurrCode", "VND");
            vnpay.AddRequestData("vnp_IpAddr", "127.0.0.1");
            vnpay.AddRequestData("vnp_Locale", "vn");
            vnpay.AddRequestData("vnp_OrderInfo", orderInfo);
            vnpay.AddRequestData("vnp_OrderType", "other");
            vnpay.AddRequestData("vnp_ReturnUrl", returnUrl);
            vnpay.AddRequestData("vnp_TxnRef", orderId.ToString());

            string paymentUrl = vnpay.CreateRequestUrl(_vnpUrl, _vnpHashSecret.Trim());

            Console.WriteLine($"🔵 VNPay Payment URL: {paymentUrl}");
            return paymentUrl;
        }

        public async Task<string> CreateMomoPaymentUrl(int orderId, decimal amount, string orderInfo, string returnUrl)
        {
            try
            {
                var requestId = Guid.NewGuid().ToString();
                var orderId_str = $"ORDER_{orderId}_{DateTime.Now.Ticks}";
                
                // Create raw signature data - ĐÚNG THỨ TỰ theo docs MoMo
                var rawData = $"accessKey={_momoAccessKey}" +
                             $"&amount={amount:0}" +
                             $"&extraData=" +
                             $"&ipnUrl={returnUrl}" +
                             $"&orderId={orderId_str}" +
                             $"&orderInfo={orderInfo}" +
                             $"&partnerCode={_momoPartnerCode}" +
                             $"&redirectUrl={returnUrl}" +
                             $"&requestId={requestId}" +
                             $"&requestType=payWithMethod";

                var signature = HmacSHA256(_momoSecretKey, rawData);

                // Create request body theo format MoMo API v2
                var requestData = new
                {
                    partnerCode = _momoPartnerCode,
                    partnerName = "GymMaster",
                    storeId = "GymMasterStore",
                    requestId = requestId,
                    amount = (long)amount,
                    orderId = orderId_str,
                    orderInfo = orderInfo,
                    redirectUrl = returnUrl,
                    ipnUrl = returnUrl,
                    lang = "vi",
                    requestType = "payWithMethod",
                    autoCapture = true,
                    extraData = "",
                    orderGroupId = "",
                    signature = signature
                };

                // Call Momo API
                var jsonContent = JsonSerializer.Serialize(requestData);
                var content = new StringContent(jsonContent, Encoding.UTF8, "application/json");
                
                Console.WriteLine($"🔵 MoMo Request: {jsonContent}");
                
                var response = await _httpClient.PostAsync(_momoEndpoint, content);
                var responseContent = await response.Content.ReadAsStringAsync();
                
                Console.WriteLine($"🔵 MoMo Response: {responseContent}");
                
                // Parse response
                var momoResponse = JsonSerializer.Deserialize<MomoResponse>(responseContent, new JsonSerializerOptions 
                { 
                    PropertyNameCaseInsensitive = true 
                });

                if (momoResponse != null && momoResponse.ResultCode == 0 && !string.IsNullOrEmpty(momoResponse.PayUrl))
                {
                    return momoResponse.PayUrl;
                }
                
                // Nếu lỗi, throw exception thay vì trả về mock URL
                Console.WriteLine($"⚠️ MoMo API returned error code: {momoResponse?.ResultCode}, message: {momoResponse?.Message}");
                throw new Exception($"MoMo API error: {momoResponse?.Message ?? "Unknown error"}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Error creating Momo payment: {ex.Message}");
                throw; // Re-throw exception để controller xử lý
            }
        }

        public bool VerifyVNPayCallback(Dictionary<string, string> queryParams)
        {
            var vnpay = new VNPayLibrary();

            foreach (var param in queryParams)
            {
                if (!string.IsNullOrEmpty(param.Value))
                {
                    vnpay.AddResponseData(param.Key, param.Value);
                }
            }

            string vnpSecureHash = vnpay.GetResponseData("vnp_SecureHash");
            bool checkSignature = vnpay.ValidateSignature(vnpSecureHash, _vnpHashSecret.Trim());

            return checkSignature;
        }

        public bool VerifyMomoCallback(Dictionary<string, string> queryParams)
        {
            if (!queryParams.ContainsKey("signature"))
                return false;

            var signature = queryParams["signature"];
            
            var rawData = $"accessKey={_momoAccessKey}" +
                         $"&amount={queryParams.GetValueOrDefault("amount", "")}" +
                         $"&extraData={queryParams.GetValueOrDefault("extraData", "")}" +
                         $"&message={queryParams.GetValueOrDefault("message", "")}" +
                         $"&orderId={queryParams.GetValueOrDefault("orderId", "")}" +
                         $"&orderInfo={queryParams.GetValueOrDefault("orderInfo", "")}" +
                         $"&orderType={queryParams.GetValueOrDefault("orderType", "")}" +
                         $"&partnerCode={_momoPartnerCode}" +
                         $"&payType={queryParams.GetValueOrDefault("payType", "")}" +
                         $"&requestId={queryParams.GetValueOrDefault("requestId", "")}" +
                         $"&responseTime={queryParams.GetValueOrDefault("responseTime", "")}" +
                         $"&resultCode={queryParams.GetValueOrDefault("resultCode", "")}" +
                         $"&transId={queryParams.GetValueOrDefault("transId", "")}";

            var checkSum = HmacSHA256(_momoSecretKey, rawData);

            return checkSum.Equals(signature, StringComparison.InvariantCultureIgnoreCase);
        }

        private string HmacSHA512(string key, string data)
        {
            var keyBytes = Encoding.UTF8.GetBytes(key);
            var dataBytes = Encoding.UTF8.GetBytes(data);

            using (var hmac = new HMACSHA512(keyBytes))
            {
                var hashBytes = hmac.ComputeHash(dataBytes);
                // VNPay yêu cầu lowercase
                return BitConverter.ToString(hashBytes).Replace("-", "").ToLower();
            }
        }

        private string HmacSHA256(string key, string data)
        {
            var keyBytes = Encoding.UTF8.GetBytes(key);
            var dataBytes = Encoding.UTF8.GetBytes(data);

            using (var hmac = new HMACSHA256(keyBytes))
            {
                var hashBytes = hmac.ComputeHash(dataBytes);
                return BitConverter.ToString(hashBytes).Replace("-", "").ToLower();
            }
        }
    }

    // Momo response model
    public class MomoResponse
    {
        public string? PartnerCode { get; set; }
        public string? RequestId { get; set; }
        public string? OrderId { get; set; }
        public long Amount { get; set; }
        public long ResponseTime { get; set; }
        public string? Message { get; set; }
        public int ResultCode { get; set; }
        public string? PayUrl { get; set; }
        public string? Deeplink { get; set; }
        public string? QrCodeUrl { get; set; }
    }
}
