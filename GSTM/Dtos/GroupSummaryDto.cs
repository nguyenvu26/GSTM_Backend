namespace GSTM.Dtos
{
    public class GroupSummaryDto
    {
        public string GroupId { get; set; }
        public string Name { get; set; }
        public int TaskCount { get; set; }
        public string LeaderId { get; set; } = string.Empty;
    }
}