using System.ComponentModel.DataAnnotations;

namespace GSTM.Models
{
    public class Member
    {
        [Key]
        [StringLength(12)]
        public string MemberId { get; set; }
        [Required(ErrorMessage = "Tên là bắt buộc")]
        public string Name { get; set; }
        [Required(ErrorMessage = "Email là bắt buộc")]
        [EmailAddress(ErrorMessage = "Email không hợp lệ")]
        public string Email { get; set; }
        public string NotificationPreferences { get; set; } = "Email";
        public string? Image { get; set; }
        public string? ImageHash { get; set; }
        public string? Description { get; set; }
        [Phone(ErrorMessage = "Số điện thoại không hợp lệ")]
        public string? PhoneNumber { get; set; }
        public string? GitHubLogin { get; set; }
        public bool IsActive { get; set; } = false;
        public List<GroupMember> GroupMembers { get; set; } = new List<GroupMember>();
    }
}