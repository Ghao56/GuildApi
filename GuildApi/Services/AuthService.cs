using GuildApi.Auth;
using GuildApi.Common;
using GuildApi.Common.Exceptions;
using GuildApi.Data;
using GuildApi.Dtos;
using GuildApi.Entities;
using Microsoft.EntityFrameworkCore;
using MySqlConnector;

namespace GuildApi.Services;

public interface IAuthService
{
    Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken);
    Task<(AuthResponse Response, string Token, DateTime ExpiresAt)> LoginAsync(
        LoginRequest request, CancellationToken cancellationToken);
    void Logout();
}

public sealed class AuthService(
    AppDbContext db,
    IJwtTokenService tokenService,
    AuthSession session) : IAuthService
{
    private const string InvalidCredentials = "Sai tên đăng nhập hoặc mật khẩu.";

    // So sánh BCrypt ngay cả khi không tìm thấy user để thời gian phản hồi không lộ tài khoản tồn tại.
    private static readonly string DummyHash = BCrypt.Net.BCrypt.HashPassword("Abc@123");

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken)
    {
        var username = request.Username.Trim();
        var displayName = request.DisplayName.Trim();

        if (displayName.Length == 0)
        {
            throw new BadRequestException("DisplayName là bắt buộc.");
        }

        if (await db.Players.AnyAsync(player => player.Username == username, cancellationToken))
        {
            throw new ConflictException("Username đã tồn tại.");
        }

        var player = new Player
        {
            Username = username,
            DisplayName = displayName,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
            Gold = 1000,
            Role = Roles.Player,
            IsLocked = false
        };

        db.Players.Add(player);

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is MySqlException { Number: 1062 })
        {
            throw new ConflictException("Username đã tồn tại.");
        }

        return new AuthResponse(player.Username, player.DisplayName, player.Role);
    }

    public async Task<(AuthResponse Response, string Token, DateTime ExpiresAt)> LoginAsync(
        LoginRequest request, CancellationToken cancellationToken)
    {
        var username = request.Username.Trim();
        var player = await db.Players
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.Username == username, cancellationToken);

        if (player is null)
        {
            BCrypt.Net.BCrypt.Verify(request.Password, DummyHash);
            throw new UnauthorizedException(InvalidCredentials);
        }

        if (!BCrypt.Net.BCrypt.Verify(request.Password, player.PasswordHash))
        {
            throw new UnauthorizedException(InvalidCredentials);
        }

        // Chỉ kiểm tra khóa sau khi mật khẩu đúng.
        if (player.IsLocked)
        {
            throw new ForbiddenException("Tài khoản đã bị khóa.");
        }

        var (token, expiresAt) = tokenService.Create(player);
        return (new AuthResponse(player.Username, player.DisplayName, player.Role), token, expiresAt);
    }

    public void Logout() => session.SignOut();
}
