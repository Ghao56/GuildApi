using System.ComponentModel.DataAnnotations;

namespace GuildApi.Dtos;

public sealed record MeGuildResponse(int GuildId, string GuildName, string Rank, int ContributedGold);

public sealed record MeResponse(
    int PlayerId,
    string Username,
    string DisplayName,
    int Gold,
    string Role,
    MeGuildResponse? Guild);

public sealed class ChangePasswordRequest
{
    [Required(ErrorMessage = "Mật khẩu hiện tại là bắt buộc.")]
    public string CurrentPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "Mật khẩu mới là bắt buộc.")]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "Mật khẩu mới phải có từ 6 đến 100 ký tự.")]
    public string NewPassword { get; set; } = string.Empty;
}
