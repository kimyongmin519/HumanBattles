using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Networking.Dtos;

namespace Networking
{
    public static class GuildApi
    {
        public static Task<ApiResult<List<GuildListItem>>> ListAsync(string search = "", int page = 1,
            CancellationToken ct = default)
            => ApiClient.Instance.GetAsync<List<GuildListItem>>(
                $"/api/guild?search={Uri.EscapeDataString(search ?? "")}&page={page}&pageSize=20", ct);

        public static Task<ApiResult<GuildResponse>> MeAsync(CancellationToken ct = default)
            => ApiClient.Instance.GetAsync<GuildResponse>("/api/guild/me", ct);

        public static Task<ApiResult<GuildResponse>> CreateAsync(string name, bool approval = true,
            CancellationToken ct = default)
            => ApiClient.Instance.PostAsync<GuildResponse>("/api/guild",
                new CreateGuildRequest { Name = name, JoinMode = approval ? 1 : 0 }, ct);

        public static Task<ApiResult<GuildJoinResponse>> JoinAsync(int guildId, CancellationToken ct = default)
            => ApiClient.Instance.PostAsync<GuildJoinResponse>($"/api/guild/{guildId}/join", null, ct);

        public static Task<ApiResult<List<GuildJoinRequestItem>>> MyRequestsAsync(CancellationToken ct = default)
            => ApiClient.Instance.GetAsync<List<GuildJoinRequestItem>>("/api/guild/requests/mine", ct);

        public static Task<ApiResult<List<GuildJoinRequestItem>>> RequestsAsync(CancellationToken ct = default)
            => ApiClient.Instance.GetAsync<List<GuildJoinRequestItem>>("/api/guild/requests", ct);

        public static Task<ApiResult<GuildResponse>> ApproveAsync(int requestId, CancellationToken ct = default)
            => ApiClient.Instance.PostAsync<GuildResponse>($"/api/guild/requests/{requestId}/approve", null, ct);

        public static Task<ApiResult<MessageResponse>> RejectAsync(int requestId, CancellationToken ct = default)
            => ApiClient.Instance.PostAsync<MessageResponse>($"/api/guild/requests/{requestId}/reject", null, ct);

        public static Task<ApiResult<MessageResponse>> CancelMyRequestAsync(CancellationToken ct = default)
            => ApiClient.Instance.PostAsync<MessageResponse>("/api/guild/requests/mine/cancel", null, ct);

        public static Task<ApiResult<MessageResponse>> LeaveAsync(CancellationToken ct = default)
            => ApiClient.Instance.PostAsync<MessageResponse>("/api/guild/leave", null, ct);

        public static Task<ApiResult<GuildResponse>> KickAsync(int userId, CancellationToken ct = default)
            => ApiClient.Instance.PostAsync<GuildResponse>($"/api/guild/members/{userId}/kick", null, ct);

        public static Task<ApiResult<GuildResponse>> TransferAsync(int userId, CancellationToken ct = default)
            => ApiClient.Instance.PostAsync<GuildResponse>($"/api/guild/members/{userId}/transfer", null, ct);
    }
}
