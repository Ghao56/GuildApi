using GuildApi.Common;
using GuildApi.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GuildApi.Data.Configurations;

public sealed class GuildMemberConfiguration : IEntityTypeConfiguration<GuildMember>
{
    public void Configure(EntityTypeBuilder<GuildMember> builder)
    {
        builder.ToTable("GuildMember");
        builder.HasKey(member => member.PlayerId);
        builder.Property(member => member.PlayerId).ValueGeneratedNever();

        builder.Property(member => member.Rank).HasColumnType("varchar(10)").IsRequired();
        builder.Property(member => member.ContributedGold).HasColumnType("int").IsRequired();
        builder.Property(member => member.JoinedAt).HasColumnType("datetime").IsRequired();

        builder.HasOne(member => member.Guild)
            .WithMany(guild => guild.Members)
            .HasForeignKey(member => member.GuildId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(member => member.Player)
            .WithOne(player => player.GuildMember)
            .HasForeignKey<GuildMember>(member => member.PlayerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.ToTable(table => table.HasCheckConstraint("CK_GuildMember_ContributedGold", "`ContributedGold` >= 0"));
        builder.ToTable(table => table.HasCheckConstraint(
            "CK_GuildMember_Rank",
            $"`Rank` IN ('{Ranks.Leader}', '{Ranks.Officer}', '{Ranks.Member}')"));
    }
}
