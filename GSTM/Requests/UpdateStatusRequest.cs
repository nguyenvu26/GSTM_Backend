using GSTM.Enums;

namespace GSTM.Requests
{
    public class UpdateStatusRequest
    {
        public AppTaskStatus Status { get; set; }
        public ReviewStatus ReviewStatus { get; set; }
    }
}