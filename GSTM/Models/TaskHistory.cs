using GSTM.Enums;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace GSTM.Models
{
    public class TaskHistory
    {
        [Key]
        [StringLength(36)]
        public string Id { get; set; }

        [Required]
        public string TaskId { get; set; }

        public string? SubtaskId { get; set; }

        [Required]
        public TaskAction Action { get; set; }

        public string? Details { get; set; }

        [Required]
        public string CreatedBy { get; set; }

        public DateTime CreatedDate { get; set; } = DateTime.UtcNow;

        [ForeignKey("TaskId")]
        public AppTask Task { get; set; }

        [ForeignKey("SubtaskId")]
        public Subtask? Subtask { get; set; }
    }
}