using GuildApi.Common.Exceptions;

namespace GuildApi.Common;

public static class Paging
{
    public static void Validate(int page, int pageSize)
    {
        if (page < 1)
        {
            throw new BadRequestException("page phải lớn hơn hoặc bằng 1.");
        }

        if (pageSize is < 1 or > 20)
        {
            throw new BadRequestException("pageSize phải nằm trong khoảng 1 đến 20.");
        }
    }

    public static string EscapeLike(string value) => value
        .Replace("\\", "\\\\")
        .Replace("%", "\\%")
        .Replace("_", "\\_");
}
