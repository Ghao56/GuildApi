namespace GuildApi.Entities;

public class GuildMember
{
    public int PlayerId { get; set; }
    public int GuildId { get; set; }
    public string Rank { get; set; } = string.Empty;
    public int ContributedGold { get; set; }
    public DateTime JoinedAt { get; set; }

    public Player Player { get; set; } = null!;
    public Guild Guild { get; set; } = null!;
}
