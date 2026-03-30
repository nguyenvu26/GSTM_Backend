using GSTM.Constants;
using GSTM.Dtos;
using GSTM.IRepository;
using GSTM.IService;
using GSTM.Models;
using GSTM.Response;

namespace GSTM.Services
{
    public class MessageService : IMessageService
    {
        private readonly IMessageRepository _messageRepository;
        private readonly IGroupRepository _groupRepository;
        private readonly IMemberRepository _memberRepository;

        public MessageService(IMessageRepository messageRepository, IGroupRepository groupRepository, IMemberRepository memberRepository)
        {
            _messageRepository = messageRepository;
            _groupRepository = groupRepository;
            _memberRepository = memberRepository;
        }

        public async Task<ApiResponse<bool>> SendGroupMessageAsync(string groupId, string senderId, string content)
        {
            if (string.IsNullOrWhiteSpace(content))
                return ApiResponse<bool>.Fail("Nội dung tin nhắn không được để trống.");

            var group = await _groupRepository.GetGroupByIdAsync(groupId);
            if (group == null)
                return ApiResponse<bool>.Fail(ErrorMessage.GroupNotFound);

            var sender = await _memberRepository.GetMemberByIdAsync(senderId);
            if (sender == null)
                return ApiResponse<bool>.Fail(ErrorMessage.MemberNotFound);

            var message = new Message
            {
                Content = content,
                SentAt = DateTime.Now,
                GroupId = groupId,
                SenderId = senderId
            };

            await _messageRepository.AddGroupMessageAsync(message);
            return ApiResponse<bool>.Ok(true);
        }

        public async Task<ApiResponse<List<MessageDto>>> GetGroupMessagesAsync(string groupId)
        {
            var messages = await _messageRepository.GetGroupMessagesAsync(groupId);
            var messageDtos = messages.Select(m => new MessageDto
            {
                MessageId = m.MessageId,
                Content = m.Content,
                SentAt = m.SentAt,
                SenderName = m.Sender.Name,
                SenderId = m.SenderId,
                Image = m.Sender.Image
            }).ToList();

            return ApiResponse<List<MessageDto>>.Ok(messageDtos);
        }

        public async Task<ApiResponse<bool>> SendPrivateMessageAsync(string senderId, string receiverId, string content)
        {
            if (string.IsNullOrWhiteSpace(content))
                return ApiResponse<bool>.Fail("Nội dung tin nhắn không được để trống.");

            var sender = await _memberRepository.GetMemberByIdAsync(senderId);
            if (sender == null)
                return ApiResponse<bool>.Fail(ErrorMessage.MemberNotFound);

            var receiver = await _memberRepository.GetMemberByIdAsync(receiverId);
            if (receiver == null)
                return ApiResponse<bool>.Fail(ErrorMessage.MemberNotFound);

            var message = new PrivateMessage
            {
                Content = content,
                SentAt = DateTime.Now,
                SenderId = senderId,
                ReceiverId = receiverId
            };

            await _messageRepository.AddPrivateMessageAsync(message);
            return ApiResponse<bool>.Ok(true);
        }

        public async Task<ApiResponse<List<MessageDto>>> GetPrivateMessagesAsync(string senderId, string receiverId)
        {
            var messages = await _messageRepository.GetPrivateMessagesAsync(senderId, receiverId);
            await _messageRepository.MarkMessagesAsReadAsync(receiverId, senderId);
            var messageDtos = messages.Select(m => new MessageDto
            {
                MessageId = m.MessageId,
                Content = m.Content,
                SentAt = m.SentAt,
                SenderName = m.Sender.Name,
                SenderId = m.SenderId,
                Image = m.Sender.Image
            }).ToList();

            return ApiResponse<List<MessageDto>>.Ok(messageDtos);
        }

        public async Task<ApiResponse<List<ConversationSummaryDto>>> GetPrivateConversationsAsync(string currentUserId)
        {
            var conversations = await _messageRepository.GetPrivateConversationListAsync(currentUserId);
            return ApiResponse<List<ConversationSummaryDto>>.Ok(conversations);
        }

        public async Task<int> CountUnreadConversationsAsync(string currentUserId)
        {
            return await _messageRepository.CountUnreadConversationsAsync(currentUserId);
        }

        public async Task MarkMessagesAsReadAsync(string senderId, string receiverId)
        {
            await _messageRepository.MarkMessagesAsReadAsync(senderId, receiverId);
        }
    }
}