namespace GuildApi.Dtos;

public sealed record MyJoinRequestResponse(
    int RequestId,
    int? GuildId,
    string GuildName,
    string Status,
    DateTime CreatedAt,
    DateTime? HandledAt);

public sealed record PendingJoinRequestResponse(
    int RequestId,
    string Username,
    string DisplayName,
    DateTime CreatedAt);
