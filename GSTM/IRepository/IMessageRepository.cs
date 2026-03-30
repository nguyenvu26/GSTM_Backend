using GSTM.Dtos;
using GSTM.Models;

namespace GSTM.IRepository
{
    public interface IMessageRepository
    {
        Task AddGroupMessageAsync(Message message);
        Task<List<Message>> GetGroupMessagesAsync(string groupId);
        Task AddPrivateMessageAsync(PrivateMessage message);
        Task<List<PrivateMessage>> GetPrivateMessagesAsync(string senderId, string receiverId);
        Task<List<ConversationSummaryDto>> GetPrivateConversationListAsync(string currentUserId);
        Task<int> CountUnreadConversationsAsync(string currentUserId);
        Task MarkMessagesAsReadAsync(string senderId, string receiverId);
    }
}