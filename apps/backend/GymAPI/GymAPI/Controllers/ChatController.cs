using System.Security.Claims;
using GymAPI.DTOs;
using GymAPI.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GymAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ChatController : ControllerBase
    {
        private readonly IChatService _chatService;

        public ChatController(IChatService chatService)
        {
            _chatService = chatService;
        }

        [HttpPost("message")]
        public async Task<ActionResult<ChatResponseDto>> SendMessage(
            [FromBody] ChatRequestDto request
        )
        {
            if (string.IsNullOrWhiteSpace(request.Message))
            {
                return BadRequest(new { message = "Tin nhắn không được để trống" });
            }

            // Get user ID if authenticated
            int? userId = null;
            if (User.Identity?.IsAuthenticated == true)
            {
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (int.TryParse(userIdClaim, out var parsedUserId))
                {
                    userId = parsedUserId;
                }
            }

            var response = await _chatService.SendMessageAsync(
                request.Message,
                request.SessionId,
                userId
            );
            return Ok(response);
        }

        [HttpGet("history/{sessionId}")]
        public async Task<ActionResult<List<ChatHistoryDto>>> GetHistory(string sessionId)
        {
            if (string.IsNullOrWhiteSpace(sessionId))
            {
                return BadRequest(new { message = "Session ID không hợp lệ" });
            }

            var history = await _chatService.GetChatHistoryAsync(sessionId);
            return Ok(history);
        }
    }
}
