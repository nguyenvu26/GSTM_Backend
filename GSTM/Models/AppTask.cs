using GSTM.Enums;
using GSTM.Models;
using System.ComponentModel.DataAnnotations;

public class AppTask
{
    [Key]
    [StringLength(12)]
    public string TaskId { get; set; }
    [Required(ErrorMessage = "Tiêu đề nhiệm vụ là bắt buộc")]
    public string Title { get; set; }
    public string Description { get; set; }
    public List<string>? Attachments { get; set; }
    public DateTime Deadline { get; set; }
    public DateTime CreatedDate { get; set; }

    public DateTime? UpdatedDate { get; set; }
    public AppTaskStatus Status { get; set; }
    public TaskType TaskType { get; set; }
    [Required]
    public string GroupId { get; set; }
    public Group Group { get; set; }
    public string? AssignedMemberId { get; set; }
    public Member? AssignedMember { get; set; }
    public string? ReviewerId { get; set; }
    public Member? Reviewer { get; set; }
    public List<Subtask> Subtasks { get; set; } = new List<Subtask>();
    public string? RepositoryUrl { get; set; }
    public bool IsContainer { get; set; }
    public bool IsDocumentRequired { get; set; }
    public int Progress { get; set; }
    public ReviewStatus ReviewStatus { get; set; }
}