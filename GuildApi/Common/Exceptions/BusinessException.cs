namespace GuildApi.Common.Exceptions;

public abstract class BusinessException(string message) : Exception(message)
{
    public abstract int StatusCode { get; }
}

public sealed class BadRequestException(string message) : BusinessException(message)
{
    public override int StatusCode => StatusCodes.Status400BadRequest;
}

public sealed class UnauthorizedException(string message) : BusinessException(message)
{
    public override int StatusCode => StatusCodes.Status401Unauthorized;
}

public sealed class ForbiddenException(string message) : BusinessException(message)
{
    public override int StatusCode => StatusCodes.Status403Forbidden;
}

public sealed class NotFoundException(string message) : BusinessException(message)
{
    public override int StatusCode => StatusCodes.Status404NotFound;
}

public sealed class ConflictException(string message) : BusinessException(message)
{
    public override int StatusCode => StatusCodes.Status409Conflict;
}
