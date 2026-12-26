using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using Microsoft.AspNetCore.SignalR;

namespace HumanBattleServer.Hubs;

public class SubUserIdProvider : IUserIdProvider
{
    public string? GetUserId(HubConnectionContext connection)
        => int.TryParse(connection.User?.FindFirst(JwtRegisteredClaimNames.Sub)?.Value, out int id) && id > 0
            ? id.ToString(CultureInfo.InvariantCulture) : null;
}
