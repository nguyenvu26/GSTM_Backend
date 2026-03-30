using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace GSTM.Models
{
    public class TaskAttachment
    {
        [Key]
        [StringLength(36)]
        public string Id { get; set; }

        [Required]
        public string TaskId { get; set; }

        public string? SubtaskId { get; set; }

        [Required]
        [StringLength(500)]
        public string DocUrl { get; set; }

        [Required]
        public string UploadedBy { get; set; }

        public DateTime UploadedDate { get; set; } = DateTime.UtcNow;

        [ForeignKey("TaskId")]
        public AppTask Task { get; set; }

        [ForeignKey("SubtaskId")]
        public Subtask? Subtask { get; set; }
    }
}