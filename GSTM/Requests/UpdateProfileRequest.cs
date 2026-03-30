using System.ComponentModel.DataAnnotations;

namespace GSTM.Requests
{
    public class UpdateProfileRequest
    {
        [Required(ErrorMessage = "Tên là bắt buộc")]
        public string Name { get; set; }

        [Required(ErrorMessage = "Email là bắt buộc")]
        [EmailAddress(ErrorMessage = "Email không hợp lệ")]
        public string Email { get; set; }
        public string? Description { get; set; }
    }
}