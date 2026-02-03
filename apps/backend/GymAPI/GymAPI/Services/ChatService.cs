using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using GymAPI.Data;
using GymAPI.DTOs;
using GymAPI.Models;
using Microsoft.EntityFrameworkCore;

namespace GymAPI.Services
{
    public class ChatService : IChatService
    {
        private readonly GymDbContext _context;
        private readonly IConfiguration _configuration;
        private readonly HttpClient _httpClient;
        private readonly string _chatGptApiKey;

        public ChatService(
            GymDbContext context,
            IConfiguration configuration,
            HttpClient httpClient
        )
        {
            _context = context;
            _configuration = configuration;
            _httpClient = httpClient;

            // Try to get from environment variable first, then fallback to appsettings.json
            _chatGptApiKey =
                Environment.GetEnvironmentVariable("CHATGPT_API_KEY")
                ?? _configuration["ChatGPTApiKey"]
                ?? throw new InvalidOperationException(
                    "ChatGPT API key not configured. Please set CHATGPT_API_KEY in .env file"
                );

            // Log API key status (masked for security)
            var maskedKey =
                _chatGptApiKey.Length > 12
                    ? _chatGptApiKey.Substring(0, 12)
                        + "..."
                        + _chatGptApiKey.Substring(_chatGptApiKey.Length - 6)
                    : "***";
            Console.WriteLine($"✅ ChatService initialized with ChatGPT API Key: {maskedKey}");
        }

        public async Task<ChatResponseDto> SendMessageAsync(
            string message,
            string? sessionId,
            int? userId
        )
        {
            // Generate session ID if not provided
            if (string.IsNullOrEmpty(sessionId))
            {
                sessionId = Guid.NewGuid().ToString();
            }

            // Get product list for context
            var products = await GetProductSummariesAsync();

            // Get response from ChatGPT with product recommendations
            var (response, recommendedProductIds) = await GetChatGPTResponseWithProductsAsync(
                message,
                products
            );

            // Save to database
            var chatMessage = new ChatMessage
            {
                UserId = userId,
                SessionId = sessionId,
                Message = message,
                Response = response,
                CreatedAt = DateTime.UtcNow,
            };

            _context.ChatMessages.Add(chatMessage);
            await _context.SaveChangesAsync();

            return new ChatResponseDto
            {
                Response = response,
                SessionId = sessionId,
                Timestamp = chatMessage.CreatedAt,
                RecommendedProductIds = recommendedProductIds,
            };
        }

        public async Task<List<ChatHistoryDto>> GetChatHistoryAsync(string sessionId)
        {
            var history = await _context
                .ChatMessages.Where(c => c.SessionId == sessionId)
                .OrderBy(c => c.CreatedAt)
                .Select(c => new ChatHistoryDto
                {
                    Id = c.Id,
                    Message = c.Message,
                    Response = c.Response,
                    CreatedAt = c.CreatedAt,
                })
                .ToListAsync();

            return history;
        }

        // danh sách sản phẩm 
        private async Task<List<ProductSummaryDto>> GetProductSummariesAsync()
        {
            return await _context
                .Products.Select(p => new ProductSummaryDto
                {
                    Id = p.Id,
                    Name = p.Name,
                    BasePrice = p.BasePrice,
                    Description = p.Description,
                })
                .ToListAsync();
        }

        private async Task<(
            string response,
            List<int>? productIds
        )> GetChatGPTResponseWithProductsAsync(string userMessage, List<ProductSummaryDto> products)
        {
            try
            {
                // Chuyển danh sách sản phẩm thành text dễ đọc
                var productContext = string.Join(
                    "\n",
                    products.Select(p =>
                        $"ID: {p.Id}, Tên: {p.Name}, Giá: {p.BasePrice:N0}đ, Mô tả: {p.Description}"
                    )
                );

                //promt mẫu trong chatbox
                var systemPrompt =
                    $@"Bạn là trợ lý ảo của phòng gym. Bạn chỉ trả lời các câu hỏi liên quan đến:
                                    - Tập gym, thể hình, thể dục
                                    - Dinh dưỡng thể thao, chế độ ăn cho người tập gym
                                    - Các bài tập, kỹ thuật tập luyện
                                    - Gói tập, dịch vụ phòng gym
                                    - Huấn luyện viên cá nhân (PT)
                                    - Thiết bị tập luyện
                                    - Sức khỏe và thể chất
                                    - Sản phẩm bổ sung thể thao (protein, vitamin, dụng cụ tập)

                                    Nếu câu hỏi KHÔNG liên quan đến các chủ đề trên, hãy trả lời: ""Xin lỗi, đây không phải là lĩnh vực của tớ. Tớ chỉ có thể tư vấn về các vấn đề liên quan đến gym và tập luyện thôi nhé!""

                                    DANH SÁCH SẢN PHẨM CỦA PHÒNG GYM:
                                    {productContext}

                                    KHI NGƯỜI DÙNG HỎI VỀ SẢN PHẨM (protein, whey, vitamin, dụng cụ tập, v.v.):
                                    1. Trả lời câu hỏi một cách chi tiết và hữu ích
                                    2. Gợi ý các sản phẩm phù hợp từ danh sách trên
                                    3. Trả về response theo định dạng JSON:
                                    {{
                                      ""text"": ""Câu trả lời của bạn ở đây..."",
                                      ""recommendedProductIds"": [1, 2, 3]
                                    }}

                                    Nếu KHÔNG gợi ý sản phẩm, chỉ trả về text thông thường (không cần JSON).

                                    Hãy trả lời thân thiện, nhiệt tình và chuyên nghiệp bằng tiếng Việt.";

                var requestBody = new
                {
                    model = "gpt-4o-mini",
                    messages = new[]
                    {
                        new { role = "system", content = systemPrompt },
                        new { role = "user", content = userMessage },
                    },
                    temperature = 0.7,
                    max_tokens = 1500,
                };

                var jsonContent = JsonSerializer.Serialize(requestBody);
                var content = new StringContent(jsonContent, Encoding.UTF8, "application/json");

                var url = "https://api.openai.com/v1/chat/completions";

                Console.WriteLine($"🔵 Calling ChatGPT API...");
                Console.WriteLine($"🔵 Model: gpt-4o-mini");
                Console.WriteLine($"🔵 Request body length: {jsonContent.Length} chars");

                // Add Authorization header
                _httpClient.DefaultRequestHeaders.Clear();
                _httpClient.DefaultRequestHeaders.Add("Authorization", $"Bearer {_chatGptApiKey}");

                var response = await _httpClient.PostAsync(url, content);

                if (!response.IsSuccessStatusCode)
                {
                    var errorContent = await response.Content.ReadAsStringAsync();
                    Console.WriteLine($"❌ ChatGPT API Error!");
                    Console.WriteLine($"❌ Status Code: {response.StatusCode}");
                    Console.WriteLine($"❌ Error Response: {errorContent}");
                    return ("Xin lỗi, tớ đang gặp sự cố kỹ thuật. Vui lòng thử lại sau nhé!", null);
                }

                Console.WriteLine($"✅ ChatGPT API Success! Status: {response.StatusCode}");

                var responseContent = await response.Content.ReadAsStringAsync();
                var jsonResponse = JsonSerializer.Deserialize<JsonElement>(responseContent);

                // Extract text from response
                if (
                    jsonResponse.TryGetProperty("choices", out var choices)
                    && choices.GetArrayLength() > 0
                )
                {
                    var firstChoice = choices[0];
                    if (
                        firstChoice.TryGetProperty("message", out var message)
                        && message.TryGetProperty("content", out var contentElement)
                    )
                    {
                        var responseText =
                            contentElement.GetString() ?? "Xin lỗi, tớ không hiểu câu hỏi của bạn.";

                        // Try to parse JSON response for product recommendations
                        var (text, productIds) = ParseProductRecommendation(responseText);
                        return (text, productIds);
                    }
                }

                return ("Xin lỗi, tớ không thể xử lý câu hỏi này.", null);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Exception calling ChatGPT API!");
                Console.WriteLine($"❌ Exception Type: {ex.GetType().Name}");
                Console.WriteLine($"❌ Message: {ex.Message}");
                Console.WriteLine($"❌ Stack Trace: {ex.StackTrace}");
                if (ex.InnerException != null)
                {
                    Console.WriteLine($"❌ Inner Exception: {ex.InnerException.Message}");
                }
                return ("Xin lỗi, tớ đang gặp sự cố kỹ thuật. Vui lòng thử lại sau nhé!", null);
            }
        }

        private (string text, List<int>? productIds) ParseProductRecommendation(string response)
        {
            try
            {
                // Tìm JSON trong response
                var jsonMatch = Regex.Match(
                    response,
                    @"\{[\s\S]*""text""[\s\S]*""recommendedProductIds""[\s\S]*\}"
                );

                if (jsonMatch.Success)
                {
                    var jsonStr = jsonMatch.Value;
                    var jsonDoc = JsonDocument.Parse(jsonStr);
                    var root = jsonDoc.RootElement;

                    var text = root.GetProperty("text").GetString() ?? response;
                    var productIds = new List<int>();

                    if (root.TryGetProperty("recommendedProductIds", out var idsElement))
                    {
                        foreach (var id in idsElement.EnumerateArray())
                        {
                            productIds.Add(id.GetInt32());
                        }
                    }

                    //Nếu không phải JSON, trả về TEXT thông thường
                    return (text, productIds.Count > 0 ? productIds : null);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error parsing product recommendation: {ex.Message}");
            }

            // If not JSON or parsing failed, return as plain text
            return (response, null);
        }
    }
}
