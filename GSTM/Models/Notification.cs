using System.ComponentModel.DataAnnotations;

namespace GSTM.Models
{
    public class Notification
    {
        [Key]
        [StringLength(12)]
        public string NotificationId { get; set; }
        [Required(ErrorMessage = "Nội dung thông báo là bắt buộc")]
        public string Content { get; set; }
        public DateTime CreatedAt { get; set; }
        public bool IsRead { get; set; }
        [Required]
        public string MemberId { get; set; }
        public Member Member { get; set; }
    }
}