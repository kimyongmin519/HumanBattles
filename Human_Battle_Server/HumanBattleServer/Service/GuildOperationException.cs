namespace HumanBattleServer.Service;

public class GuildOperationException : Exception
{
    public int StatusCode { get; }
    public string Code { get; }

    public GuildOperationException(int statusCode, string code, string message) : base(message)
    {
        StatusCode = statusCode;
        Code = code;
    }
}
