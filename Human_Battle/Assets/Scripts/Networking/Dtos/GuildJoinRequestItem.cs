using System;

namespace Networking.Dtos
{
    public class GuildJoinRequestItem
    {
        public int Id { get; set; }
        public int GuildId { get; set; }
        public string GuildName { get; set; }
        public int UserId { get; set; }
        public string Nickname { get; set; }
        public DateTime RequestedAt { get; set; }
    }
}
