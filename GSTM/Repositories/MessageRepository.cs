using GSTM.Data;
using GSTM.Dtos;
using GSTM.IRepository;
using GSTM.Models;
using GSTM.Utilities;
using Microsoft.EntityFrameworkCore;

namespace GSTM.Repositories
{
    public class MessageRepository : IMessageRepository
    {
        private readonly ApplicationDbContext _context;
        private readonly IdGenerator _idGenerator;

        public MessageRepository(ApplicationDbContext context, IdGenerator idGenerator)
        {
            _context = context;
            _idGenerator = idGenerator;
        }

        public async Task AddGroupMessageAsync(Message message)
        {
            message.MessageId = _idGenerator.GenerateId<Message>("MSG");
            _context.Messages.Add(message);
            await _context.SaveChangesAsync();
        }

        public async Task<List<Message>> GetGroupMessagesAsync(string groupId)
        {
            return await _context.Messages
                .Where(m => m.GroupId == groupId)
                .Include(m => m.Sender)
                .OrderBy(m => m.SentAt)
                .ToListAsync();
        }

        public async Task AddPrivateMessageAsync(PrivateMessage message)
        {
            message.MessageId = _idGenerator.GenerateId<PrivateMessage>("PRV");
            _context.PrivateMessages.Add(message);
            await _context.SaveChangesAsync();
        }

        public async Task<List<PrivateMessage>> GetPrivateMessagesAsync(string senderId, string receiverId)
        {
            return await _context.PrivateMessages
                .Where(m => (m.SenderId == senderId && m.ReceiverId == receiverId) || (m.SenderId == receiverId && m.ReceiverId == senderId))
                .Include(m => m.Sender)
                .OrderBy(m => m.SentAt)
                .ToListAsync();
        }

        public async Task<List<ConversationSummaryDto>> GetPrivateConversationListAsync(string currentUserId)
        {
            var messages = await _context.PrivateMessages
                .Where(m => m.SenderId == currentUserId || m.ReceiverId == currentUserId)
                .Include(m => m.Sender)
                .Include(m => m.Receiver)
                .OrderByDescending(m => m.SentAt)
                .ToListAsync();

            var conversations = messages
                .GroupBy(m => m.SenderId == currentUserId ? m.ReceiverId : m.SenderId)
                .Select(g =>
                {
                    var lastMsg = g.First();
                    var partner = lastMsg.SenderId == currentUserId ? lastMsg.Receiver : lastMsg.Sender;
                    var hasUnread = g.Any(m => m.ReceiverId == currentUserId && !m.IsRead);

                    return new ConversationSummaryDto
                    {
                        PartnerId = partner.MemberId,
                        PartnerName = partner.Name,
                        LastMessageContent = lastMsg.Content,
                        LastMessageTime = lastMsg.SentAt,
                        PartnerImage = partner.Image,
                        HasUnread = hasUnread
                    };
                })
                .ToList();

            return conversations;
        }

        public async Task<int> CountUnreadConversationsAsync(string currentUserId)
        {
            var unreadSenderCount = await _context.PrivateMessages
                .Where(m => m.ReceiverId == currentUserId && !m.IsRead)
                .Select(m => m.SenderId)
                .Distinct()
                .CountAsync();

            return unreadSenderCount;
        }

        public async Task MarkMessagesAsReadAsync(string senderId, string receiverId)
        {
            var unreadMessages = await _context.PrivateMessages
                .Where(m => m.SenderId == senderId && m.ReceiverId == receiverId && !m.IsRead)
                .ToListAsync();

            foreach (var message in unreadMessages)
            {
                message.IsRead = true;
            }

            if (unreadMessages.Any())
            {
                await _context.SaveChangesAsync();
            }
        }
    }
}