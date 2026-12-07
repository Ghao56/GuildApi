using System.ComponentModel.DataAnnotations;

namespace GuildApi.Dtos;

public sealed record MemberResponse(
    int PlayerId,
    string Username,
    string DisplayName,
    string Rank,
    int ContributedGold,
    DateTime JoinedAt);

public sealed class ContributionRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Số vàng góp phải lớn hơn 0.")]
    public int Amount { get; set; }
}

public sealed record AdminPlayerResponse(
    int PlayerId,
    string Username,
    string DisplayName,
    int Gold,
    bool IsLocked,
    string? GuildName);
