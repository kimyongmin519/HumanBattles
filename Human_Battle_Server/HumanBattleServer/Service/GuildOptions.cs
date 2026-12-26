using System.ComponentModel.DataAnnotations;

namespace HumanBattleServer.Service;

public class GuildOptions
{
    [Range(1, 1000)]
    public int Capacity { get; set; } = 20;
}
