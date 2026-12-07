using System.IdentityModel.Tokens.Jwt;

namespace GuildApi.Auth;

/// <summary>Đọc/ghi cookie đăng nhập và thu hồi token của request hiện tại.</summary>
public sealed class AuthSession(
    IHttpContextAccessor accessor,
    TokenDenylist denylist)
{
    private HttpContext Context =>
        accessor.HttpContext ?? throw new InvalidOperationException("Không có HttpContext.");

    /// <summary>Ghi token vào cookie HttpOnly. Secure theo scheme của request, không theo môi trường.</summary>
    public void SignIn(string token, DateTime expiresAt)
    {
        Context.Response.Cookies.Append(AuthKeys.CookieName, token, BuildOptions(expiresAt));
    }

    public void SignOut()
    {
        RevokeCurrentToken();
        Context.Response.Cookies.Delete(AuthKeys.CookieName, BuildOptions(null));
    }

    public void RevokeCurrentToken()
    {
        var jti = Context.User.FindFirst(JwtRegisteredClaimNames.Jti)?.Value;
        var exp = Context.User.FindFirst(JwtRegisteredClaimNames.Exp)?.Value;

        if (string.IsNullOrEmpty(jti) || !long.TryParse(exp, out var seconds))
        {
            return;
        }

        denylist.Revoke(jti, DateTimeOffset.FromUnixTimeSeconds(seconds).UtcDateTime);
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
