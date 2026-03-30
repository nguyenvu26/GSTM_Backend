using GSTM.Dtos;
using GSTM.Response;

namespace GSTM.IService
{
    public interface IMessageService
    {
        Task<ApiResponse<bool>> SendGroupMessageAsync(string groupId, string senderId, string content);
        Task<ApiResponse<List<MessageDto>>> GetGroupMessagesAsync(string groupId);
        Task<ApiResponse<bool>> SendPrivateMessageAsync(string senderId, string receiverId, string content);
        Task<ApiResponse<List<MessageDto>>> GetPrivateMessagesAsync(string senderId, string receiverId);
        Task<ApiResponse<List<ConversationSummaryDto>>> GetPrivateConversationsAsync(string currentUserId);
        Task<int> CountUnreadConversationsAsync(string currentUserId);
        Task MarkMessagesAsReadAsync(string senderId, string receiverId);
    }
}