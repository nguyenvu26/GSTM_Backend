using GSTM.Enums;
using GSTM.Models;
using System.ComponentModel.DataAnnotations;

public class GroupMember
{
    [Key]
    [StringLength(12)]
    public string GroupMemberId { get; set; }
    [Required]
    public string GroupId { get; set; }
    public Group Group { get; set; }
    [Required]
    public string MemberId { get; set; }
    public Member Member { get; set; }
    public RoleInGroup Role { get; set; }
    public DateTime JoinedAt { get; set; }
}