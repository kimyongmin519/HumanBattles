using System;
using System.Collections.Generic;

namespace Networking.Dtos
{
    public class GuildResponse
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string JoinMode { get; set; }
        public DateTime CreatedAt { get; set; }
        public int MemberCount { get; set; }
        public int Capacity { get; set; }
        public List<GuildMemberResponse> Members { get; set; } = new List<GuildMemberResponse>();
    }
}
