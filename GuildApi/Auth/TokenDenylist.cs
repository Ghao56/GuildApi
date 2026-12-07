using Microsoft.Extensions.Caching.Memory;

namespace GuildApi.Auth;

/// <summary>Danh sách token đã thu hồi (jti -> hết hạn). Mất khi restart - đã ghi trong README.</summary>
public sealed class TokenDenylist(IMemoryCache cache)
{
    public void Revoke(string jti, DateTime expiresAt)
    {
        var ttl = expiresAt - DateTime.UtcNow;
        if (ttl <= TimeSpan.Zero)
        {
            return;
        }

        cache.Set(Key(jti), true, ttl);
    }

    public bool IsRevoked(string jti) => cache.TryGetValue(Key(jti), out _);

    private static string Key(string jti) => $"revoked:{jti}";
}
