using System.ComponentModel.DataAnnotations;

namespace GSTM.Requests
{
    public class GroupRequest
    {
        [Required(ErrorMessage = "Tên nhóm là bắt buộc")]
        public string Name { get; set; }
        [Required(ErrorMessage = "Mô tả nhóm là bắt buộc")]
        public string Description { get; set; }
        [Required(ErrorMessage = "ID trưởng nhóm là bắt buộc")]
        public string LeaderId { get; set; }
    }
}