using GSTM.IRepository;
using GSTM.IService;
using GSTM.Repositories;
using GSTM.Requests;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace GSTM.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class MessageController : ControllerBase
    {
        private readonly IMessageService _messageService;
        private readonly IMemberRepository _memberRepository;

        public MessageController(IMessageService messageService, IMemberRepository memberRepository)
        {
            _messageService = messageService;
            _memberRepository = memberRepository;
        }

        [HttpPost("group/{groupId}")]
        public async Task<IActionResult> SendGroupMessage(string groupId, [FromBody] SendMessageRequest request)
        {
            var senderId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var member = await _memberRepository.GetMemberByEmailAsync(senderId);
            var response = await _messageService.SendGroupMessageAsync(groupId, member.MemberId, request.Content);
            return response.Success ? Ok(true) : BadRequest(response.ErrorMessage);
        }

        [HttpGet("group/{groupId}")]
        public async Task<IActionResult> GetGroupMessages(string groupId)
        {
            var response = await _messageService.GetGroupMessagesAsync(groupId);
            return response.Success ? Ok(response.Data) : BadRequest(response.ErrorMessage);
        }

        [HttpPost("private")]
        public async Task<IActionResult> SendPrivateMessage([FromBody] SendPrivateMessageRequest request)
        {
            var senderId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            var member = await _memberRepository.GetMemberByEmailAsync(senderId);
            var response = await _messageService.SendPrivateMessageAsync(member.MemberId, request.ReceiverId, request.Content);
            return response.Success ? Ok(true) : BadRequest(response.ErrorMessage);
        }

        [HttpGet("private/{receiverId}")]
        public async Task<IActionResult> GetPrivateMessages(string receiverId)
        {
            try
            {
                var senderId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
                var member = await _memberRepository.GetMemberByEmailAsync(senderId);
                var response = await _messageService.GetPrivateMessagesAsync(member.MemberId, receiverId);
                return response.Success ? Ok(response.Data) : BadRequest(response.ErrorMessage);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"GetPrivateMessages Error: {ex.Message}, StackTrace: {ex.StackTrace}");
                return StatusCode(500, new { error = $"Server error: {ex.Message}" });
            }
        }

        [HttpGet("private/conversations")]
        public async Task<IActionResult> GetPrivateConversations()
        {
            try
            {
                var email = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var member = await _memberRepository.GetMemberByEmailAsync(email);
                if (member == null) return BadRequest("Người dùng không tồn tại.");

                var response = await _messageService.GetPrivateConversationsAsync(member.MemberId);
                return response.Success ? Ok(response.Data) : BadRequest(response.ErrorMessage);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"GetPrivateConversations Error: {ex.Message}");
                return StatusCode(500, new { error = "Lỗi máy chủ" });
            }
        }

        [HttpGet("private/unread-conversations")]
        public async Task<IActionResult> CountUnreadConversations()
        {
            var email = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var member = await _memberRepository.GetMemberByEmailAsync(email);
            if (member == null) return BadRequest("Người dùng không tồn tại.");

            var count = await _messageService.CountUnreadConversationsAsync(member.MemberId);
            return Ok(count);
        }

        [HttpPost("private/mark-as-read/{senderId}")]
        [Authorize]
        public async Task<IActionResult> MarkMessagesAsRead(string senderId)
        {
            try
            {
                var email = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var member = await _memberRepository.GetMemberByEmailAsync(email);
                if (member == null) return BadRequest("Người dùng không tồn tại.");

                await _messageService.MarkMessagesAsReadAsync(senderId, member.MemberId);
                return Ok(true);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"MarkMessagesAsRead Error: {ex.Message}, StackTrace: {ex.StackTrace}");
                return StatusCode(500, new { error = "Lỗi máy chủ" });
            }
        }
    }
}