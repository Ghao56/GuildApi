using System.ComponentModel.DataAnnotations;

namespace GuildApi.Dtos;

public sealed record GuildListItemResponse(
    int GuildId,
    string GuildName,
    string LeaderName,
    int MemberCount,
    int MaxMembers,
    int Treasury);

public sealed class CreateGuildRequest
{
    [Required(ErrorMessage = "Tên bang là bắt buộc.")]
    [StringLength(50, ErrorMessage = "Tên bang tối đa 50 ký tự.")]
    public string GuildName { get; set; } = string.Empty;
}

public sealed class UpdateGuildRequest
{
    [Required(ErrorMessage = "Tên bang là bắt buộc.")]
    [StringLength(50, ErrorMessage = "Tên bang tối đa 50 ký tự.")]
    public string GuildName { get; set; } = string.Empty;

    [Range(10, 50, ErrorMessage = "MaxMembers phải nằm trong khoảng 10 đến 50.")]
    public int MaxMembers { get; set; }
}

public sealed class TransferLeaderRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "playerId không hợp lệ.")]
    public int PlayerId { get; set; }
}
