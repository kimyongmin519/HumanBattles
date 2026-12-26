namespace HumanBattleServer.Service;

public class MatchmakingOperationException : Exception
{
    public int StatusCode { get; }
    public string Code { get; }

    public MatchmakingOperationException(int statusCode, string code, string message) : base(message)
    {
        StatusCode = statusCode;
        Code = code;
    }
}
