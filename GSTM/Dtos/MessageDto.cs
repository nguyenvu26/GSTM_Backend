namespace GSTM.Dtos
{
    public class MessageDto
    {
        public string MessageId { get; set; }
        public string Content { get; set; }
        public DateTime SentAt { get; set; }
        public string SenderId { get; set; }
        public string SenderName { get; set; }
        public string? Image { get; set; }
    }
}