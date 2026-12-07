using GuildApi.Common;
using GuildApi.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

namespace GuildApi.Auth;

public sealed class GuildRankRequirement(string minimumRank) : IAuthorizationRequirement
{
    public string MinimumRank { get; } = minimumRank;
}

/// <summary>Rank luôn đọc từ CSDL tại thời điểm gọi, không lấy từ JWT.</summary>
public sealed class GuildRankAuthorizationHandler(AppDbContext db) : AuthorizationHandler<GuildRankRequirement>
{
    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        GuildRankRequirement requirement)
    {
        var sub = context.User.FindFirst("sub")?.Value;
        if (!int.TryParse(sub, out var playerId))
        {
            context.Fail();
            return;
        }

        var rank = await db.GuildMembers
            .AsNoTracking()
            .Where(member => member.PlayerId == playerId)
            .Select(member => member.Rank)
            .FirstOrDefaultAsync();

        if (rank is null)
        {
            context.Fail(new AuthorizationFailureReason(this, "Bạn chưa tham gia bang hội nào."));
            return;
        }

        if (Ranks.Order(rank) > Ranks.Order(requirement.MinimumRank))
        {
            context.Fail(new AuthorizationFailureReason(this, "Bạn không đủ quyền trong bang để thực hiện thao tác này."));
            return;
        }

        context.Succeed(requirement);
    }
}
