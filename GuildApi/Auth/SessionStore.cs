using System.Security.Cryptography;
using Microsoft.Extensions.Caching.Memory;

namespace GuildApi.Auth;

/// <summary>Phiên phía server: mã phiên ngẫu nhiên -> JWT. Cookie chỉ chứa mã phiên.
/// Restart server thì mọi phiên mất (an toàn: bắt đăng nhập lại, không làm token cũ sống lại).</summary>
public sealed class SessionStore(IMemoryCache cache)
{
    public string Create(string token, DateTime expiresAt)
    {
        var sessionId = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        cache.Set(Key(sessionId), token, new DateTimeOffset(expiresAt));
        return sessionId;
    }

    public string? GetToken(string sessionId) =>
        cache.TryGetValue(Key(sessionId), out string? token) ? token : null;

    public void Remove(string sessionId) => cache.Remove(Key(sessionId));

    private static string Key(string sessionId) => $"session:{sessionId}";
}
