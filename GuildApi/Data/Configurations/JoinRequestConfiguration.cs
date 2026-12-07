using GuildApi.Common;
using GuildApi.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GuildApi.Data.Configurations;

public sealed class JoinRequestConfiguration : IEntityTypeConfiguration<JoinRequest>
{
    public void Configure(EntityTypeBuilder<JoinRequest> builder)
    {
        builder.ToTable("JoinRequest");
        builder.HasKey(request => request.RequestId);

        builder.Property(request => request.Status).HasColumnType("varchar(10)").IsRequired();
        builder.Property(request => request.CreatedAt).HasColumnType("datetime").IsRequired();
        builder.Property(request => request.HandledAt).HasColumnType("datetime");

        builder.HasOne(request => request.Player)
            .WithMany(player => player.JoinRequests)
            .HasForeignKey(request => request.PlayerId)
            .OnDelete(DeleteBehavior.Restrict);

        // Cho phép NULL để giữ lại đơn Rejected sau khi giải tán bang (xem README - GIẢ ĐỊNH).
        builder.HasOne(request => request.Guild)
            .WithMany(guild => guild.JoinRequests)
            .HasForeignKey(request => request.GuildId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.ToTable(table => table.HasCheckConstraint(
            "CK_JoinRequest_Status",
            $"`Status` IN ('{RequestStatuses.Pending}', '{RequestStatuses.Accepted}', '{RequestStatuses.Rejected}', '{RequestStatuses.Cancelled}')"));
    }
}
