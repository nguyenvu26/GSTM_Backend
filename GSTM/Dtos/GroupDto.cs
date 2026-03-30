namespace GSTM.Dtos
{
    public class GroupDto
    {
        public string GroupId { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public string LeaderId { get; set; }
        public string LeaderName { get; set; }
        public int MemberCount { get; set; }
        public string Role { get; set; }
        public string Link { get; set; }
        public string GroupMemberId { get; set; }
        public List<GroupMemberDto> GroupMembers { get; set; } = new List<GroupMemberDto>();
    }
}