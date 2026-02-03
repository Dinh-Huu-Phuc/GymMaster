namespace GymAPI.DTOs
{
    public class LeaderboardDto
    {
        public int UserId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string? AvatarUrl { get; set; }
        public string? MembershipId { get; set; }
        public int Points { get; set; }
        public int LikeCount { get; set; }
        public int CommentCount { get; set; }
    }
}
