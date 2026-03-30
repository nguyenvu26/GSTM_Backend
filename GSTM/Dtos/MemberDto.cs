namespace GSTM.Dtos
{
    public class MemberDto
    {
        public string MemberId { get; set; }
        public string Name { get; set; }
        public string Email { get; set; }
        public string NotificationPreferences { get; set; }
        public string? Image { get; set; }
        public string? Description { get; set; }
        public DateTime JoinDate { get; set; }
        public string Role { get; set; }
        public bool IsActive { get; set; }
    }
}