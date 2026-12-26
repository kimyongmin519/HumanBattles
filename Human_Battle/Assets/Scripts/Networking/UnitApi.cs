using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Networking.Dtos;

namespace Networking
{
    public static class UnitApi
    {
        public static Task<ApiResult<List<UnitDefinitionResponse>>> DefinitionsAsync(CancellationToken ct = default)
            => ApiClient.Instance.GetAsync<List<UnitDefinitionResponse>>("/api/units/definitions", ct);

        public static Task<ApiResult<List<UserUnitResponse>>> MeAsync(CancellationToken ct = default)
            => ApiClient.Instance.GetAsync<List<UserUnitResponse>>("/api/units/me", ct);

        public static Task<ApiResult<DeckResponse>> GetDeckAsync(CancellationToken ct = default)
            => ApiClient.Instance.GetAsync<DeckResponse>("/api/units/deck", ct);

        public static Task<ApiResult<DeckResponse>> SaveDeckAsync(IReadOnlyList<int> unitIds, CancellationToken ct = default)
            => ApiClient.Instance.PutAsync<DeckResponse>("/api/units/deck",
                new SaveDeckRequest { UnitDefinitionIds = new List<int>(unitIds) }, ct);
    }
}
