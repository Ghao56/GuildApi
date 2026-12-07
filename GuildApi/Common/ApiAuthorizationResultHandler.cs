using GuildApi.Auth;
using GuildApi.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;

namespace GuildApi.Common;

/// <summary>401/403 của tầng authorization luôn trả {"message"} tiếng Việt.</summary>
public sealed class ApiAuthorizationResultHandler : IAuthorizationMiddlewareResultHandler
{
    private readonly AuthorizationMiddlewareResultHandler _default = new();

    public async Task HandleAsync(
        RequestDelegate next,
        HttpContext context,
        AuthorizationPolicy policy,
        PolicyAuthorizationResult authorizeResult)
    {
        if (authorizeResult.Challenged)
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            var message = context.Items[AuthKeys.FailureMessage] as string ?? Messages.NotAuthenticated;
            await context.Response.WriteAsJsonAsync(new MessageResponse(message));
            return;
        }

        if (authorizeResult.Forbidden)
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            var reason = authorizeResult.AuthorizationFailure?.FailureReasons
                .Select(item => item.Message)
                .FirstOrDefault(message => !string.IsNullOrWhiteSpace(message));
            await context.Response.WriteAsJsonAsync(new MessageResponse(reason ?? Messages.NoPermission));
            return;
        }

        await _default.HandleAsync(next, context, policy, authorizeResult);
    }
}
