using System.Collections.Generic;

namespace Networking.Dtos
{
    public class BattleDeckResponse
    {
        public List<BattleDeckUnitResponse> Units { get; set; } = new();
    }
}
