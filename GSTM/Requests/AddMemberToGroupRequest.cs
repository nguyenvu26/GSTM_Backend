using GSTM.Enums;
using System.ComponentModel.DataAnnotations;

namespace GSTM.Requests
{
    public class AddMemberToGroupRequest
    {
        [Required(ErrorMessage = "Email là bắt buộc")]
        public string Email { get; set; }
        [Required(ErrorMessage = "Vai trò là bắt buộc")]
        public RoleInGroup Role { get; set; }
    }
}