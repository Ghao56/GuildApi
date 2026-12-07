using GuildApi.Entities;

namespace GuildApi.Auth;

public static class AuthKeys
{
    public const string CookieName = "access_token";
    public const string FailureMessage = "AuthFailureMessage";
    public const string CurrentPlayer = "CurrentPlayer";
}

public sealed class JwtOptions
{
    public string Issuer { get; set; } = string.Empty;
    public string Audience { get; set; } = string.Empty;
    public string Key { get; set; } = string.Empty;
    public int ExpiryMinutes { get; set; } = 60;
}

/// <summary>Player đã được OnTokenValidated nạp cho request hiện tại.</summary>
public sealed class CurrentPlayerAccessor(IHttpContextAccessor accessor)
{
    public Player Player =>
        accessor.HttpContext?.Items[AuthKeys.CurrentPlayer] as Player
        ?? throw new InvalidOperationException("Request chưa được xác thực.");
}
