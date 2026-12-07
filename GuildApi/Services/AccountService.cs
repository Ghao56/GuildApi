using GuildApi.Auth;
using GuildApi.Common.Exceptions;
using GuildApi.Data;
using GuildApi.Dtos;
using Microsoft.EntityFrameworkCore;

namespace GuildApi.Services;

public interface IAccountService
{
    Task<MeResponse> GetMeAsync(CancellationToken cancellationToken);
    Task ChangePasswordAsync(ChangePasswordRequest request, CancellationToken cancellationToken);
}

public sealed class AccountService(
    AppDbContext db,
    CurrentPlayerAccessor current,
    AuthSession session) : IAccountService
{
    public async Task<MeResponse> GetMeAsync(CancellationToken cancellationToken)
    {
        var playerId = current.Player.PlayerId;

        var player = await db.Players
            .AsNoTracking()
            .Where(item => item.PlayerId == playerId)
            .Select(item => new
            {
                item.PlayerId,
                item.Username,
                item.DisplayName,
                item.Gold,
                item.Role,
                GuildId = (int?)item.GuildMember!.GuildId,
                GuildName = item.GuildMember!.Guild.GuildName,
                Rank = item.GuildMember!.Rank,
                ContributedGold = (int?)item.GuildMember!.ContributedGold
            })
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy tài khoản.");

        var guild = player.GuildId is null
            ? null
            : new MeGuildResponse(player.GuildId.Value, player.GuildName!, player.Rank!, player.ContributedGold ?? 0);

        return new MeResponse(player.PlayerId, player.Username, player.DisplayName, player.Gold, player.Role, guild);
    }

    public async Task ChangePasswordAsync(ChangePasswordRequest request, CancellationToken cancellationToken)
    {
        var player = await db.Players
            .FirstOrDefaultAsync(item => item.PlayerId == current.Player.PlayerId, cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy tài khoản.");

        if (!BCrypt.Net.BCrypt.Verify(request.CurrentPassword, player.PasswordHash))
        {
            throw new BadRequestException("Mật khẩu hiện tại không đúng.");
        }

        if (BCrypt.Net.BCrypt.Verify(request.NewPassword, player.PasswordHash))
        {
            throw new BadRequestException("Mật khẩu mới phải khác mật khẩu hiện tại.");
        }

        player.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.NewPassword);
        await db.SaveChangesAsync(cancellationToken);

        // Claim pwd đã đổi nên mọi token cũ chết ngay; hủy phiên hiện tại và xóa cookie.
        session.SignOut();
    }
}
