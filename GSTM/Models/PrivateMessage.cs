using System.ComponentModel.DataAnnotations;

namespace GSTM.Models
{
    public class PrivateMessage
    {
        [Key]
        [StringLength(12)]
        public string MessageId { get; set; }
        [Required(ErrorMessage = "Nội dung tin nhắn là bắt buộc")]
        public string Content { get; set; }
        public DateTime SentAt { get; set; }
        [Required]
        public string SenderId { get; set; }
        public Member Sender { get; set; }
        [Required]
        public string ReceiverId { get; set; }
        public Member Receiver { get; set; }
        public bool IsRead { get; set; } = false;
    }
}