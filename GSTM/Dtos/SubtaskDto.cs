using GSTM.Enums;

namespace GSTM.Dtos
{
    public class SubtaskDto
    {
        public string SubtaskId { get; set; }
        public string TaskId { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public List<string>? Attachments { get; set; }
        public DateTime CreatedDate { get; set; }
        public DateTime? UpdatedDate { get; set; }
        public AppTaskStatus Status { get; set; }
        public TaskType TaskType { get; set; }
        public string? AssignedMemberId { get; set; }
        public string? AssignedMemberName { get; set; }
        public string? ReviewerId { get; set; }
        public string? ReviewerName { get; set; }
        public ReviewStatus ReviewStatus { get; set; }
        public bool IsDocumentRequired { get; set; }
        public int? Progress { get; set; }
        public string? RepositoryUrl { get; set; }
    }
}