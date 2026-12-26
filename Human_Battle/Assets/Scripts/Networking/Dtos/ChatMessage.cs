#nullable disable
using System;

namespace Networking.Dtos
{
    public class ChatMessage
    {
        public string Channel { get; set; }
        public string Nickname { get; set; }
        public string Text { get; set; }
        public int GuildId { get; set; }
        public int SenderId { get; set; }
        public DateTime SentAt { get; set; }
    }
}
