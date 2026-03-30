namespace GSTM.Dtos
{
    public class NotificationDto
    {
        public string NotificationId { get; set; }
        public string Content { get; set; }
        public DateTime CreatedAt { get; set; }
        public bool IsRead { get; set; }
    }
}