using GSTM.Enums;
using System.ComponentModel.DataAnnotations;

namespace GSTM.Requests
{
    public class TaskRequest
    {
        [Required(ErrorMessage = "Tiêu đề nhiệm vụ là bắt buộc")]
        public string Title { get; set; }
        public string Description { get; set; }
        public List<string>? Attachments { get; set; }
        [Required(ErrorMessage = "Hạn chót là bắt buộc")]
        public DateTime Deadline { get; set; }
        [Required(ErrorMessage = "ID nhóm là bắt buộc")]
        public string GroupId { get; set; }
        [Required(ErrorMessage = "Người nhận là bắt buộc")]
        public string AssignedMemberId { get; set; }
        public AppTaskStatus Status { get; set; }
        public TaskType TaskType { get; set; }
        [Required(ErrorMessage = "Người duyệt là bắt buộc")]
        public string ReviewerId { get; set; }
        public bool IsContainer { get; set; }
        public bool IsDocumentRequired { get; set; }
        public string? RepositoryUrl { get; set; }
    }
}