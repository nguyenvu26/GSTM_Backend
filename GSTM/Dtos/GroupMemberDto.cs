using GSTM.Enums;

namespace GSTM.Dtos
{
    public class GroupMemberDto
    {
        public string GroupMemberId { get; set; }
        public string GroupId { get; set; }
        public string MemberId { get; set; }
        public string Role { get; set; }
        public DateTime JoinedAt { get; set; }
    }
}