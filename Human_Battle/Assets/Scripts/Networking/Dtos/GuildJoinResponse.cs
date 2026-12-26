namespace Networking.Dtos
{
    public class GuildJoinResponse
    {
        public string Status { get; set; }
        public GuildResponse Guild { get; set; }
        public int? RequestId { get; set; }
    }
}
