using System.ComponentModel.DataAnnotations;

namespace GSTM.Requests
{
    public class UploadAvatarRequest
    {
        [Required]
        public IFormFile ImageFile { get; set; }
    }
}