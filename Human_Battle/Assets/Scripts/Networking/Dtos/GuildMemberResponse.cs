using System;

namespace Networking.Dtos
{
    public class GuildMemberResponse
    {
        public int UserId { get; set; }
        public string Nickname { get; set; }
        public string Role { get; set; }
        public DateTime JoinedAt { get; set; }
    }
}
