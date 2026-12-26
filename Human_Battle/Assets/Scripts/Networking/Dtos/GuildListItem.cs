namespace Networking.Dtos
{
    public class GuildListItem
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string JoinMode { get; set; }
        public int MemberCount { get; set; }
        public int Capacity { get; set; }
    }
}
