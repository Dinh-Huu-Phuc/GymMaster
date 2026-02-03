using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Web;

namespace GymAPI.Services
{
    public class VNPayLibrary
    {
        private readonly SortedList<string, string> _requestData = new SortedList<string, string>(new VNPayCompare());
        private readonly SortedList<string, string> _responseData = new SortedList<string, string>(new VNPayCompare());

        public void AddRequestData(string key, string value)
        {
            if (!string.IsNullOrEmpty(value))
            {
                _requestData.Add(key, value);
            }
        }

        public void AddResponseData(string key, string value)
        {
            if (!string.IsNullOrEmpty(value))
            {
                _responseData.Add(key, value);
            }
        }

        public string GetResponseData(string key)
        {
            return _responseData.TryGetValue(key, out string? value) ? value : string.Empty;
        }

        public string CreateRequestUrl(string baseUrl, string vnpHashSecret)
        {
            // Build query string - VNPay yêu cầu:
            // 1. Key không encode (vì là ASCII thuần)
            // 2. Value dùng UrlEncode (space → +, special chars → %XX UPPERCASE)
            var queryBuilder = new StringBuilder();
            
            foreach (var kv in _requestData)
            {
                if (!string.IsNullOrEmpty(kv.Value))
                {
                    if (queryBuilder.Length > 0) queryBuilder.Append('&');
                    // Key không encode (vnp_Amount, vnp_Command, etc.)
                    queryBuilder.Append(kv.Key);
                    queryBuilder.Append('=');
                    // Value encode với UrlEncode (space → +)
                    // Sau đó uppercase các %xx để match VNPay
                    string encodedValue = System.Web.HttpUtility.UrlEncode(kv.Value);
                    // Convert %xx to %XX (uppercase hex)
                    encodedValue = UppercaseUrlEncode(encodedValue);
                    queryBuilder.Append(encodedValue);
                }
            }

            string dataToSign = queryBuilder.ToString();
            
            // Debug logging
            Console.WriteLine("=== VNPAY DEBUG ===");
            Console.WriteLine($"HASH_DATA: {dataToSign}");
            Console.WriteLine($"Secret (trimmed, length={vnpHashSecret.Trim().Length}): {vnpHashSecret.Trim()}");

            // Calculate hash - lowercase hex
            string vnpSecureHash = HmacSHA512(vnpHashSecret.Trim(), dataToSign);
            Console.WriteLine($"Hash (lowercase): {vnpSecureHash}");

            // Build final URL - query string giống hệt HASH_DATA
            string paymentUrl = $"{baseUrl}?{dataToSign}&vnp_SecureHash={vnpSecureHash}";
            Console.WriteLine($"QUERY_NO_HASH: {dataToSign}");
            Console.WriteLine($"Final URL: {paymentUrl}");

            return paymentUrl;
        }

        // Helper: Convert %xx to %XX (uppercase hex encoding)
        private string UppercaseUrlEncode(string value)
        {
            var result = new StringBuilder();
            for (int i = 0; i < value.Length; i++)
            {
                if (value[i] == '%' && i + 2 < value.Length)
                {
                    // Found %xx, convert to %XX
                    result.Append('%');
                    result.Append(char.ToUpper(value[i + 1]));
                    result.Append(char.ToUpper(value[i + 2]));
                    i += 2;
                }
                else
                {
                    result.Append(value[i]);
                }
            }
            return result.ToString();
        }

        public bool ValidateSignature(string inputHash, string secretKey)
        {
            string rspRaw = GetResponseData();
            string myChecksum = HmacSHA512(secretKey.Trim(), rspRaw);
            return myChecksum.Equals(inputHash, StringComparison.InvariantCultureIgnoreCase);
        }

        private string GetResponseData()
        {
            var queryBuilder = new StringBuilder();
            
            if (_responseData.ContainsKey("vnp_SecureHashType"))
            {
                _responseData.Remove("vnp_SecureHashType");
            }

            if (_responseData.ContainsKey("vnp_SecureHash"))
            {
                _responseData.Remove("vnp_SecureHash");
            }

            foreach (var kv in _responseData)
            {
                if (!string.IsNullOrEmpty(kv.Value))
                {
                    if (queryBuilder.Length > 0) queryBuilder.Append('&');
                    // Key không encode
                    queryBuilder.Append(kv.Key);
                    queryBuilder.Append('=');
                    // Value encode với uppercase %XX
                    string encodedValue = System.Web.HttpUtility.UrlEncode(kv.Value);
                    encodedValue = UppercaseUrlEncode(encodedValue);
                    queryBuilder.Append(encodedValue);
                }
            }

            return queryBuilder.ToString();
        }

        private string HmacSHA512(string key, string inputData)
        {
            byte[] keyBytes = Encoding.UTF8.GetBytes(key);
            byte[] inputBytes = Encoding.UTF8.GetBytes(inputData);
            
            using (var hmac = new HMACSHA512(keyBytes))
            {
                byte[] hashValue = hmac.ComputeHash(inputBytes);
                // Return lowercase hex (theo VNPay docs mới nhất)
                var hash = new StringBuilder();
                foreach (byte b in hashValue)
                {
                    hash.Append(b.ToString("x2"));
                }
                return hash.ToString();
            }
        }
    }

    public class VNPayCompare : IComparer<string>
    {
        public int Compare(string? x, string? y)
        {
            if (x == y) return 0;
            if (x == null) return -1;
            if (y == null) return 1;
            // Use Ordinal comparison
            return string.Compare(x, y, StringComparison.Ordinal);
        }
    }
}
