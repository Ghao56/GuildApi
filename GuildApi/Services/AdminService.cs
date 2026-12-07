using GuildApi.Common;
using GuildApi.Common.Exceptions;
using GuildApi.Data;
using GuildApi.Dtos;
using Microsoft.EntityFrameworkCore;

namespace GuildApi.Services;

public interface IAdminService
{
    Task<PagedResponse<AdminPlayerResponse>> GetPlayersAsync(
        int page, int pageSize, string? keyword, CancellationToken cancellationToken);
    Task SetLockedAsync(int playerId, bool isLocked, CancellationToken cancellationToken);
}

public sealed class AdminService(AppDbContext db) : IAdminService
{
    public async Task<PagedResponse<AdminPlayerResponse>> GetPlayersAsync(
        int page, int pageSize, string? keyword, CancellationToken cancellationToken)
    {
        Paging.Validate(page, pageSize);

        var query = db.Players.AsNoTracking().Where(player => player.Role == Roles.Player);
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var pattern = $"%{Paging.EscapeLike(keyword.Trim())}%";
            query = query.Where(player => EF.Functions.Like(player.Username, pattern, "\\"));
        }

        var totalItems = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderBy(player => player.Username)
            .ThenBy(player => player.PlayerId)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(player => new AdminPlayerResponse(
                player.PlayerId,
                player.Username,
                player.DisplayName,
                player.Gold,
                player.IsLocked,
                player.GuildMember != null ? player.GuildMember.Guild.GuildName : null))
            .ToListAsync(cancellationToken);

        return new PagedResponse<AdminPlayerResponse>(
            items, page, pageSize, totalItems, (int)Math.Ceiling(totalItems / (double)pageSize));
    }

    public async Task SetLockedAsync(int playerId, bool isLocked, CancellationToken cancellationToken)
    {
        var player = await db.Players.FirstOrDefaultAsync(item => item.PlayerId == playerId, cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy người chơi.");

        if (player.Role == Roles.Admin)
        {
            throw new BadRequestException(isLocked
                ? "Không thể khóa tài khoản Admin."
                : "Không thể mở khóa tài khoản Admin.");
        }

        player.IsLocked = isLocked;
        await db.SaveChangesAsync(cancellationToken);
    }
}
