using System.ComponentModel.DataAnnotations;
using HumanBattleServer.Entities;

namespace HumanBattleServer.Dtos;

public class CreateGuildRequest
{
    [Required, StringLength(50, MinimumLength = 1)]
    public string Name { get; set; } = null!;
    [EnumDataType(typeof(GuildJoinMode))]
    public GuildJoinMode JoinMode { get; set; } = GuildJoinMode.Approval;
}
