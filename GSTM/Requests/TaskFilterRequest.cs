using GSTM.Enums;

namespace GSTM.Requests
{
    public class TaskFilterRequest
    {
        public string? TaskName { get; set; }
        public AppTaskStatus? Status { get; set; }
        public string? MemberName { get; set; }
        public int PageNumber { get; set; } = 1;
        public int PageSize { get; set; } = 5;
    }
}