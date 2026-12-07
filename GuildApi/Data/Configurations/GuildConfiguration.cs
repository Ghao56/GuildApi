using GuildApi.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GuildApi.Data.Configurations;

public sealed class GuildConfiguration : IEntityTypeConfiguration<Guild>
{
    public void Configure(EntityTypeBuilder<Guild> builder)
    {
        builder.ToTable("Guild");
        builder.HasKey(guild => guild.GuildId);

        builder.Property(guild => guild.GuildName)
            .HasColumnType("varchar(50)")
            .UseCollation("utf8mb4_unicode_ci")
            .IsRequired();
        builder.HasIndex(guild => guild.GuildName).IsUnique();

        builder.Property(guild => guild.MaxMembers).HasColumnType("int").IsRequired();
        builder.Property(guild => guild.Treasury).HasColumnType("int").IsRequired();
        builder.Property(guild => guild.CreatedAt).HasColumnType("datetime").IsRequired();

        builder.ToTable(table => table.HasCheckConstraint("CK_Guild_Treasury", "`Treasury` >= 0"));
        builder.ToTable(table => table.HasCheckConstraint("CK_Guild_MaxMembers", "`MaxMembers` BETWEEN 10 AND 50"));
    }
}
