using System.Text;
using Microsoft.Extensions.Options;

namespace GuildApi.Auth;

public sealed class JwtOptionsValidator : IValidateOptions<JwtOptions>
{
    public const int MinimumKeyLength = 32;

    public ValidateOptionsResult Validate(string? name, JwtOptions options)
    {
        if (string.IsNullOrWhiteSpace(options.Issuer))
        {
            return ValidateOptionsResult.Fail("Jwt:Issuer là bắt buộc.");
        }

        if (string.IsNullOrWhiteSpace(options.Audience))
        {
            return ValidateOptionsResult.Fail("Jwt:Audience là bắt buộc.");
        }

        if (string.IsNullOrWhiteSpace(options.Key))
        {
            return ValidateOptionsResult.Fail("Jwt:Key là bắt buộc.");
        }

        if (Encoding.UTF8.GetByteCount(options.Key) < MinimumKeyLength)
        {
            return ValidateOptionsResult.Fail($"Jwt:Key phải có ít nhất {MinimumKeyLength} byte.");
        }

        if (options.ExpiryMinutes <= 0)
        {
            return ValidateOptionsResult.Fail("Jwt:ExpiryMinutes phải lớn hơn 0.");
        }

        return ValidateOptionsResult.Success;
    }
}
