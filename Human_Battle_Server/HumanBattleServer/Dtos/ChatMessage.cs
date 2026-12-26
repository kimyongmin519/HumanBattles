namespace HumanBattleServer.Dtos;

public record ChatMessage(
    string Channel, string Nickname, string Text,
    int GuildId, int SenderId, DateTime SentAt);
