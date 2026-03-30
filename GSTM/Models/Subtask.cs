using GSTM.Enums;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace GSTM.Models
{
    public class Subtask
    {
        [Key]
        [StringLength(12)]
        public string SubtaskId { get; set; }

        [Required]
        public string TaskId { get; set; }

        [ForeignKey("TaskId")]
        public AppTask Task { get; set; }

        [Required(ErrorMessage = "Tiêu đề subtask là bắt buộc")]
        [StringLength(100)]
        public string Title { get; set; }

        public string Description { get; set; }

        public List<string>? Attachments { get; set; }

        public DateTime CreatedDate { get; set; }

        public DateTime? UpdatedDate { get; set; }

        public AppTaskStatus Status { get; set; }
        public TaskType TaskType { get; set; }

        public string? AssignedMemberId { get; set; }

        [ForeignKey("AssignedMemberId")]
        public Member? AssignedMember { get; set; }

        public string? ReviewerId { get; set; }

        [ForeignKey("ReviewerId")]
        public Member? Reviewer { get; set; }
        public string? RepositoryUrl { get; set; }
        public int Progress { get; set; } = 0;
        public ReviewStatus ReviewStatus { get; set; }
        public bool IsDocumentRequired { get; set; }
    }
}