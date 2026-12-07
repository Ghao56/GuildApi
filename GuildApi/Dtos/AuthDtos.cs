using System.ComponentModel.DataAnnotations;

namespace GuildApi.Dtos;

public sealed class RegisterRequest
{
    [Required(ErrorMessage = "Username là bắt buộc.")]
    [RegularExpression("^[A-Za-z0-9]{4,20}$",
        ErrorMessage = "Username phải gồm 4-20 ký tự chữ cái không dấu hoặc chữ số.")]
    public string Username { get; set; } = string.Empty;

    [Required(ErrorMessage = "Mật khẩu là bắt buộc.")]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "Mật khẩu phải có từ 6 đến 100 ký tự.")]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "DisplayName là bắt buộc.")]
    [StringLength(50, ErrorMessage = "DisplayName tối đa 50 ký tự.")]
    public string DisplayName { get; set; } = string.Empty;
}

public sealed class LoginRequest
{
    [Required(ErrorMessage = "Username là bắt buộc.")]
    public string Username { get; set; } = string.Empty;

    [Required(ErrorMessage = "Mật khẩu là bắt buộc.")]
    public string Password { get; set; } = string.Empty;
}

public sealed record AuthResponse(string Username, string DisplayName, string Role);
