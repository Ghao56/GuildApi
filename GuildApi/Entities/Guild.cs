namespace GuildApi.Entities;

public class Guild
{
    public int GuildId { get; set; }
    public string GuildName { get; set; } = string.Empty;
    public int MaxMembers { get; set; }
    public int Treasury { get; set; }
    public DateTime CreatedAt { get; set; }

    public ICollection<GuildMember> Members { get; set; } = new List<GuildMember>();
    public ICollection<JoinRequest> JoinRequests { get; set; } = new List<JoinRequest>();
}
