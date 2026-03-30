using GSTM.Models;
using System.ComponentModel.DataAnnotations;

public class Group
{
    [Key]
    [StringLength(12)]
    public string GroupId { get; set; }
    [Required(ErrorMessage = "Tên nhóm là bắt buộc")]
    public string Name { get; set; }
    public string Description { get; set; }
    public string Link { get; set; }
    [Required]
    public string LeaderId { get; set; }
    public Member Leader { get; set; }
    public List<AppTask> Tasks { get; set; } = new List<AppTask>();
    public List<Message> Messages { get; set; } = new List<Message>();
    public List<GroupMember> GroupMembers { get; set; } = new List<GroupMember>();
}