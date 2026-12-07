namespace GuildApi.Auth;

/// <summary>Ghi/xóa cookie mã phiên và hủy phiên phía server.</summary>
public sealed class AuthSession(
    IHttpContextAccessor accessor,
    SessionStore sessions)
{
    private HttpContext Context =>
        accessor.HttpContext ?? throw new InvalidOperationException("Không có HttpContext.");

    /// <summary>Ghi mã phiên vào cookie HttpOnly. Secure theo scheme của request, không theo môi trường.</summary>
    public void SignIn(string token, DateTime expiresAt)
    {
        var sessionId = sessions.Create(token, expiresAt);
        Context.Response.Cookies.Append(AuthKeys.CookieName, sessionId, BuildOptions(expiresAt));
    }

    public void SignOut()
    {
        if (Context.Request.Cookies.TryGetValue(AuthKeys.CookieName, out var sessionId))
        {
            sessions.Remove(sessionId);
        }

        Context.Response.Cookies.Delete(AuthKeys.CookieName, BuildOptions(null));
    }

    private CookieOptions BuildOptions(DateTime? expiresAt) => new()
    {
        HttpOnly = true,
        SameSite = SameSiteMode.Strict,
        Path = "/",
        Secure = Context.Request.IsHttps,
        IsEssential = true,
        Expires = expiresAt
    };
}
