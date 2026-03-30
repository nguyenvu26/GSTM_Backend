using GSTM.Models;
using System.ComponentModel.DataAnnotations;

public class Message
{
    [Key]
    [StringLength(12)]
    public string MessageId { get; set; }
    [Required(ErrorMessage = "Nội dung tin nhắn là bắt buộc")]
    public string Content { get; set; }
    public DateTime SentAt { get; set; }
    [Required]
    public string GroupId { get; set; }
    public Group Group { get; set; }
    [Required]
    public string SenderId { get; set; }
    public Member Sender { get; set; }
}