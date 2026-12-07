namespace GuildApi.Common;

public static class Roles
{
    public const string Player = "Player";
    public const string Admin = "Admin";
}

public static class Ranks
{
    public const string Leader = "Leader";
    public const string Officer = "Officer";
    public const string Member = "Member";

    public static int Order(string rank) => rank switch
    {
        Leader => 0,
        Officer => 1,
        _ => 2
    };
}

public static class RequestStatuses
{
    public const string Pending = "Pending";
    public const string Accepted = "Accepted";
    public const string Rejected = "Rejected";
    public const string Cancelled = "Cancelled";
}

public static class Messages
{
    public const string InvalidPayload = "Dữ liệu gửi lên không đúng định dạng.";
    public const string SessionExpired = "Phiên đăng nhập đã hết hiệu lực, vui lòng đăng nhập lại.";
    public const string NotAuthenticated = "Bạn cần đăng nhập để thực hiện thao tác này.";
    public const string NoPermission = "Bạn không có quyền thực hiện thao tác này.";
    public const string ServerError = "Đã xảy ra lỗi hệ thống.";
}
