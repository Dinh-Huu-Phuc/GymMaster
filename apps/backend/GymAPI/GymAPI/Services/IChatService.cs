using GymAPI.DTOs;

namespace GymAPI.Services
{
    public interface IChatService
    {
        Task<ChatResponseDto> SendMessageAsync(string message, string? sessionId, int? userId);
        Task<List<ChatHistoryDto>> GetChatHistoryAsync(string sessionId);
    }
}
