using System.ComponentModel.DataAnnotations;

namespace GSTM.Requests
{
    public class DocUrlRequest
    {
        [Required]
        public string DocUrl { get; set; }
    }
}