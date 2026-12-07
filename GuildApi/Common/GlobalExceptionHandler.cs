using GuildApi.Common.Exceptions;
using Microsoft.AspNetCore.Diagnostics;

namespace GuildApi.Common;

public sealed class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is BusinessException business)
        {
            httpContext.Response.StatusCode = business.StatusCode;
            await httpContext.Response.WriteAsJsonAsync(new MessageResponse(business.Message), cancellationToken);
            return true;
        }

        logger.LogError(exception, "Lỗi không xử lý được tại {Path}", httpContext.Request.Path);
        httpContext.Response.StatusCode = StatusCodes.Status500InternalServerError;
        await httpContext.Response.WriteAsJsonAsync(new MessageResponse(Messages.ServerError), cancellationToken);
        return true;
    }
}
