namespace GSTM.Dtos
{
    public class ConversationSummaryDto
    {
        public string PartnerId { get; set; }
        public string PartnerName { get; set; }
        public string LastMessageContent { get; set; }
        public DateTime LastMessageTime { get; set; }
        public string? Image { get; set; }
        public bool HasUnread { get; set; }
        public string? PartnerImage { get; set; }
    }
}