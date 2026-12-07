using GuildApi.Common;
using GuildApi.Entities;
using Microsoft.EntityFrameworkCore;

namespace GuildApi.Data;

public static class DatabaseSeeder
{
    public const string DefaultPassword = "Abc@123";

    public static async Task SeedAsync(AppDbContext db, CancellationToken cancellationToken = default)
    {
        if (await db.Players.AnyAsync(cancellationToken))
        {
            return;
        }

        var passwordHash = BCrypt.Net.BCrypt.HashPassword(DefaultPassword);
        var now = DateTime.UtcNow;

        var players = new Dictionary<string, Player>
        {
            ["admin"] = MakePlayer("admin", "Quản trị viên", Roles.Admin, passwordHash),
            ["player01"] = MakePlayer("player01", "Nguyễn Văn An", Roles.Player, passwordHash),
            ["player02"] = MakePlayer("player02", "Trần Thị Bình", Roles.Player, passwordHash),
            ["player03"] = MakePlayer("player03", "Lê Hoàng Cường", Roles.Player, passwordHash),
            ["player04"] = MakePlayer("player04", "Phạm Thu Dung", Roles.Player, passwordHash),
            ["player05"] = MakePlayer("player05", "Hoàng Minh Đức", Roles.Player, passwordHash),
            ["player06"] = MakePlayer("player06", "Vũ Thị Hằng", Roles.Player, passwordHash),
            ["player07"] = MakePlayer("player07", "Đặng Quốc Huy", Roles.Player, passwordHash),
            ["player08"] = MakePlayer("player08", "Bùi Khánh Linh", Roles.Player, passwordHash),
            ["player09"] = MakePlayer("player09", "Ngô Thanh Mai", Roles.Player, passwordHash),
            ["player10"] = MakePlayer("player10", "Dương Tấn Phát", Roles.Player, passwordHash)
        };

        db.Players.AddRange(players.Values);

        var longMon = new Guild
        {
            GuildName = "Long Môn",
            MaxMembers = 10,
            Treasury = 0,
            CreatedAt = now.AddDays(-20)
        };
        var phuongHoang = new Guild
        {
            GuildName = "Phượng Hoàng",
            MaxMembers = 10,
            Treasury = 0,
            CreatedAt = now.AddDays(-15)
        };

        db.Guilds.AddRange(longMon, phuongHoang);

        db.GuildMembers.AddRange(
            MakeMember(players["player01"], longMon, Ranks.Leader, now.AddDays(-20)),
            MakeMember(players["player02"], longMon, Ranks.Officer, now.AddDays(-19)),
            MakeMember(players["player03"], longMon, Ranks.Member, now.AddDays(-18)),
            MakeMember(players["player04"], longMon, Ranks.Member, now.AddDays(-17)),
            MakeMember(players["player05"], phuongHoang, Ranks.Leader, now.AddDays(-15)),
            MakeMember(players["player06"], phuongHoang, Ranks.Officer, now.AddDays(-14)),
            MakeMember(players["player07"], phuongHoang, Ranks.Member, now.AddDays(-13)));

        db.JoinRequests.AddRange(
            new JoinRequest
            {
                Player = players["player04"],
                Guild = longMon,
                Status = RequestStatuses.Accepted,
                CreatedAt = now.AddDays(-18),
                HandledAt = now.AddDays(-17)
            },
            new JoinRequest
            {
                Player = players["player08"],
                Guild = phuongHoang,
                Status = RequestStatuses.Rejected,
                CreatedAt = now.AddDays(-12),
                HandledAt = now.AddDays(-11)
            },
            new JoinRequest
            {
                Player = players["player09"],
                Guild = longMon,
                Status = RequestStatuses.Pending,
                CreatedAt = now.AddDays(-5)
            },
            new JoinRequest
            {
                Player = players["player10"],
                Guild = phuongHoang,
                Status = RequestStatuses.Pending,
                CreatedAt = now.AddDays(-3)
            });

        await db.SaveChangesAsync(cancellationToken);
    }

    private static Player MakePlayer(string username, string displayName, string role, string passwordHash) => new()
    {
        Username = username,
        DisplayName = displayName,
        PasswordHash = passwordHash,
        Gold = 1000,
        Role = role,
        IsLocked = false
    };

    private static GuildMember MakeMember(Player player, Guild guild, string rank, DateTime joinedAt) => new()
    {
        Player = player,
        Guild = guild,
        Rank = rank,
        ContributedGold = 0,
        JoinedAt = joinedAt
    };
}
