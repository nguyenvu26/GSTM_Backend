using GSTM.Enums;

namespace GSTM.Requests
{
    public class SubtaskRequest
    {
        public string? SubtaskId { get; set; }
        public string TaskId { get; set; }
        public string Title { get; set; }
        public string? Description { get; set; }
        public List<string>? Attachments { get; set; }
        public AppTaskStatus Status { get; set; }
        public TaskType TaskType { get; set; }
        public string? AssignedMemberId { get; set; }
        public string? ReviewerId { get; set; }
        public bool IsDocumentRequired { get; set; }
        public string? RepositoryUrl { get; set; }
    }
}