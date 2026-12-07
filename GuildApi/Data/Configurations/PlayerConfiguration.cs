using GuildApi.Common;
using GuildApi.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GuildApi.Data.Configurations;

public sealed class PlayerConfiguration : IEntityTypeConfiguration<Player>
{
    public void Configure(EntityTypeBuilder<Player> builder)
    {
        builder.ToTable("Player");
        builder.HasKey(player => player.PlayerId);

        builder.Property(player => player.Username).HasColumnType("varchar(20)").IsRequired();
        builder.HasIndex(player => player.Username).IsUnique();

        builder.Property(player => player.DisplayName).HasColumnType("varchar(50)").IsRequired();
        builder.Property(player => player.PasswordHash).HasColumnType("varchar(255)").IsRequired();
        builder.Property(player => player.Gold).HasColumnType("int").IsRequired();
        builder.Property(player => player.Role).HasColumnType("varchar(10)").IsRequired();
        builder.Property(player => player.IsLocked).HasColumnType("bit(1)").IsRequired();

        builder.ToTable(table => table.HasCheckConstraint("CK_Player_Gold", "`Gold` >= 0"));
        builder.ToTable(table => table.HasCheckConstraint(
            "CK_Player_Role",
            $"`Role` IN ('{Roles.Player}', '{Roles.Admin}')"));
    }
}
