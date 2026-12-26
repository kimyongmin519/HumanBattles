using System.Threading;
using System.Threading.Tasks;
using Networking.Dtos;

namespace Networking
{
    public static class MatchmakingApi
    {
        public static Task<ApiResult<MatchmakingResponse>> MatchAsync(CancellationToken ct = default)
            => ApiClient.Instance.PostAsync<MatchmakingResponse>("/api/matchmaking", null, ct);
    }
}
