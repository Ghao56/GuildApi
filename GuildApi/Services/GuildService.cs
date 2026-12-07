using GuildApi.Auth;
using GuildApi.Common;
using GuildApi.Common.Exceptions;
using GuildApi.Data;
using GuildApi.Dtos;
using GuildApi.Entities;
using Microsoft.EntityFrameworkCore;
using MySqlConnector;

namespace GuildApi.Services;

public interface IGuildService
{
    Task<PagedResponse<GuildListItemResponse>> GetGuildsAsync(
        int page, int pageSize, string? keyword, CancellationToken cancellationToken);
    Task<GuildListItemResponse> CreateGuildAsync(CreateGuildRequest request, CancellationToken cancellationToken);
    Task<MyJoinRequestResponse> CreateJoinRequestAsync(int guildId, CancellationToken cancellationToken);
    Task<IReadOnlyList<MyJoinRequestResponse>> GetMyJoinRequestsAsync(CancellationToken cancellationToken);
    Task CancelJoinRequestAsync(int requestId, CancellationToken cancellationToken);
    Task<IReadOnlyList<MemberResponse>> GetMembersAsync(CancellationToken cancellationToken);
    Task ContributeAsync(int amount, CancellationToken cancellationToken);
    Task LeaveAsync(CancellationToken cancellationToken);
    Task<IReadOnlyList<PendingJoinRequestResponse>> GetPendingRequestsAsync(CancellationToken cancellationToken);
    Task ApproveAsync(int requestId, CancellationToken cancellationToken);
    Task RejectAsync(int requestId, CancellationToken cancellationToken);
    Task KickAsync(int playerId, CancellationToken cancellationToken);
    Task UpdateGuildAsync(UpdateGuildRequest request, CancellationToken cancellationToken);
    Task PromoteAsync(int playerId, CancellationToken cancellationToken);
    Task DemoteAsync(int playerId, CancellationToken cancellationToken);
    Task TransferLeaderAsync(int playerId, CancellationToken cancellationToken);
    Task DissolveAsync(CancellationToken cancellationToken);
}

public sealed class GuildService(
    AppDbContext db,
    CurrentPlayerAccessor current) : IGuildService
{
    private const int CreateGuildCost = 500;
    private const int MaxOfficers = 3;

    private int PlayerId => current.Player.PlayerId;

    private Task<GuildMember?> GetMembershipAsync(CancellationToken cancellationToken) =>
        db.GuildMembers.FirstOrDefaultAsync(member => member.PlayerId == PlayerId, cancellationToken);

    private async Task<GuildMember> RequireMembershipAsync(CancellationToken cancellationToken) =>
        await GetMembershipAsync(cancellationToken)
        ?? throw new ForbiddenException("Bạn chưa tham gia bang hội nào.");

    // Khóa dòng để tránh race condition; ToListAsync để MySQL nhận FOR UPDATE thay vì bọc subquery.
    private Task<List<Player>> LockPlayerAsync(int playerId, CancellationToken cancellationToken) =>
        db.Players
            .FromSqlInterpolated($"SELECT * FROM `Player` WHERE `PlayerId` = {playerId} FOR UPDATE")
            .AsNoTracking()
            .ToListAsync(cancellationToken);

    private Task<List<Guild>> LockGuildAsync(int guildId, CancellationToken cancellationToken) =>
        db.Guilds
            .FromSqlInterpolated($"SELECT * FROM `Guild` WHERE `GuildId` = {guildId} FOR UPDATE")
            .AsNoTracking()
            .ToListAsync(cancellationToken);

    // Phải gọi NGAY sau BeginTransactionAsync: câu lệnh đầu tiên trong transaction
    // là locking read để snapshot REPEATABLE READ được tạo sau khi đã giữ khóa.
    private async Task<GuildMember> LockMyMembershipAsync(CancellationToken cancellationToken)
    {
        var locked = await db.Guilds
            .FromSqlInterpolated($@"SELECT g.* FROM `Guild` g
                JOIN `GuildMember` m ON m.`GuildId` = g.`GuildId`
                WHERE m.`PlayerId` = {PlayerId} FOR UPDATE")
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        if (locked.Count == 0)
        {
            throw new ForbiddenException("Bạn chưa tham gia bang hội nào.");
        }

        return await db.GuildMembers.FirstAsync(member => member.PlayerId == PlayerId, cancellationToken);
    }

    public async Task<PagedResponse<GuildListItemResponse>> GetGuildsAsync(
        int page, int pageSize, string? keyword, CancellationToken cancellationToken)
    {
        Paging.Validate(page, pageSize);

        var query = db.Guilds.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var pattern = $"%{Paging.EscapeLike(keyword.Trim())}%";
            query = query.Where(guild => EF.Functions.Like(guild.GuildName, pattern, "\\"));
        }

        var totalItems = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderBy(guild => guild.GuildName)
            .ThenBy(guild => guild.GuildId)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(guild => new GuildListItemResponse(
                guild.GuildId,
                guild.GuildName,
                guild.Members
                    .Where(member => member.Rank == Ranks.Leader)
                    .Select(member => member.Player.DisplayName)
                    .FirstOrDefault() ?? string.Empty,
                guild.Members.Count(),
                guild.MaxMembers,
                guild.Treasury))
            .ToListAsync(cancellationToken);

        return new PagedResponse<GuildListItemResponse>(
            items, page, pageSize, totalItems, (int)Math.Ceiling(totalItems / (double)pageSize));
    }

    public async Task<GuildListItemResponse> CreateGuildAsync(
        CreateGuildRequest request, CancellationToken cancellationToken)
    {
        if (current.Player.Role == Roles.Admin)
        {
            throw new ForbiddenException("Admin không thể tham gia bang hội.");
        }

        var guildName = request.GuildName.Trim();
        if (guildName.Length == 0)
        {
            throw new BadRequestException("Tên bang là bắt buộc.");
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        var player = (await LockPlayerAsync(PlayerId, cancellationToken)).FirstOrDefault()
            ?? throw new NotFoundException("Không tìm thấy tài khoản.");
        var displayName = player.DisplayName;

        if (await GetMembershipAsync(cancellationToken) is not null)
        {
            throw new BadRequestException("Bạn đã có bang hội, không thể tạo bang mới.");
        }

        if (player.Gold < CreateGuildCost)
        {
            throw new BadRequestException("Không đủ Gold để tạo bang (cần 500 Gold).");
        }

        if (await db.Guilds.AnyAsync(guild => guild.GuildName == guildName, cancellationToken))
        {
            throw new ConflictException("Tên bang đã tồn tại.");
        }

        var deducted = await db.Players
            .Where(item => item.PlayerId == PlayerId && item.Gold >= CreateGuildCost)
            .ExecuteUpdateAsync(setters => setters.SetProperty(item => item.Gold, item => item.Gold - CreateGuildCost),
                cancellationToken);

        if (deducted == 0)
        {
            throw new BadRequestException("Không đủ Gold để tạo bang (cần 500 Gold).");
        }

        var guild = new Guild
        {
            GuildName = guildName,
            MaxMembers = 10,
            Treasury = 0,
            CreatedAt = DateTime.UtcNow
        };
        guild.Members.Add(new GuildMember
        {
            PlayerId = PlayerId,
            Rank = Ranks.Leader,
            ContributedGold = 0,
            JoinedAt = DateTime.UtcNow
        });

        db.Guilds.Add(guild);

        try
        {
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is MySqlException { Number: 1062 })
        {
            throw new ConflictException("Tên bang đã tồn tại.");
        }

        return new GuildListItemResponse(guild.GuildId, guild.GuildName, displayName, 1, guild.MaxMembers, guild.Treasury);
    }

    public async Task<MyJoinRequestResponse> CreateJoinRequestAsync(int guildId, CancellationToken cancellationToken)
    {
        if (current.Player.Role == Roles.Admin)
        {
            throw new ForbiddenException("Admin không thể tham gia bang hội.");
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        var guild = (await LockGuildAsync(guildId, cancellationToken)).FirstOrDefault()
            ?? throw new NotFoundException("Không tìm thấy bang hội.");

        if ((await LockPlayerAsync(PlayerId, cancellationToken)).Count == 0)
        {
            throw new NotFoundException("Không tìm thấy tài khoản.");
        }

        if (await GetMembershipAsync(cancellationToken) is not null)
        {
            throw new BadRequestException("Bạn đã tham gia bang hội nên không thể gửi đơn.");
        }

        var memberCount = await db.GuildMembers.CountAsync(member => member.GuildId == guildId, cancellationToken);
        if (memberCount >= guild.MaxMembers)
        {
            throw new BadRequestException("Bang đã đủ thành viên.");
        }

        var hasPending = await db.JoinRequests.AnyAsync(
            request => request.PlayerId == PlayerId && request.Status == RequestStatuses.Pending,
            cancellationToken);
        if (hasPending)
        {
            throw new ConflictException("Bạn đang có một đơn chờ duyệt.");
        }

        var joinRequest = new JoinRequest
        {
            PlayerId = PlayerId,
            GuildId = guildId,
            Status = RequestStatuses.Pending,
            CreatedAt = DateTime.UtcNow
        };

        db.JoinRequests.Add(joinRequest);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new MyJoinRequestResponse(
            joinRequest.RequestId, guildId, guild.GuildName, joinRequest.Status, joinRequest.CreatedAt, null);
    }

    public async Task<IReadOnlyList<MyJoinRequestResponse>> GetMyJoinRequestsAsync(CancellationToken cancellationToken)
    {
        var rows = await db.JoinRequests
            .AsNoTracking()
            .Where(request => request.PlayerId == PlayerId)
            .OrderByDescending(request => request.CreatedAt)
            .ThenByDescending(request => request.RequestId)
            .Select(request => new
            {
                request.RequestId,
                request.GuildId,
                GuildName = request.Guild != null ? request.Guild.GuildName : null,
                request.Status,
                request.CreatedAt,
                request.HandledAt
            })
            .ToListAsync(cancellationToken);

        return rows
            .Select(row => new MyJoinRequestResponse(
                row.RequestId,
                row.GuildId,
                row.GuildName ?? "(Bang đã giải tán)",
                row.Status,
                row.CreatedAt,
                row.HandledAt))
            .ToList();
    }

    public async Task CancelJoinRequestAsync(int requestId, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        if ((await LockPlayerAsync(PlayerId, cancellationToken)).Count == 0)
        {
            throw new NotFoundException("Không tìm thấy tài khoản.");
        }

        var joinRequest = await db.JoinRequests
            .FirstOrDefaultAsync(
                request => request.RequestId == requestId && request.PlayerId == PlayerId,
                cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy đơn xin gia nhập.");

        if (joinRequest.Status != RequestStatuses.Pending)
        {
            throw new BadRequestException("Chỉ có thể hủy đơn đang chờ duyệt.");
        }

        joinRequest.Status = RequestStatuses.Cancelled;
        joinRequest.HandledAt = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<MemberResponse>> GetMembersAsync(CancellationToken cancellationToken)
    {
        var membership = await RequireMembershipAsync(cancellationToken);

        return await db.GuildMembers
            .AsNoTracking()
            .Where(member => member.GuildId == membership.GuildId)
            .OrderBy(member => member.Rank == Ranks.Leader ? 0 : member.Rank == Ranks.Officer ? 1 : 2)
            .ThenByDescending(member => member.ContributedGold)
            .ThenBy(member => member.Player.Username)
            .Select(member => new MemberResponse(
                member.PlayerId,
                member.Player.Username,
                member.Player.DisplayName,
                member.Rank,
                member.ContributedGold,
                member.JoinedAt))
            .ToListAsync(cancellationToken);
    }

    public async Task ContributeAsync(int amount, CancellationToken cancellationToken)
    {
        if (amount <= 0)
        {
            throw new BadRequestException("Số vàng góp phải lớn hơn 0.");
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        var membership = await LockMyMembershipAsync(cancellationToken);
        var player = (await LockPlayerAsync(PlayerId, cancellationToken)).FirstOrDefault()
            ?? throw new NotFoundException("Không tìm thấy tài khoản.");
        var guild = await db.Guilds.FirstOrDefaultAsync(
                item => item.GuildId == membership.GuildId, cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy bang hội.");

        if (player.Gold < amount)
        {
            throw new BadRequestException("Số vàng góp vượt quá số Gold hiện có.");
        }

        if ((long)guild.Treasury + amount > int.MaxValue)
        {
            throw new BadRequestException("Số vàng góp vượt quá sức chứa của quỹ bang.");
        }

        var deducted = await db.Players
            .Where(item => item.PlayerId == PlayerId && item.Gold >= amount)
            .ExecuteUpdateAsync(setters => setters.SetProperty(item => item.Gold, item => item.Gold - amount),
                cancellationToken);
        if (deducted == 0)
        {
            throw new BadRequestException("Số vàng góp vượt quá số Gold hiện có.");
        }

        await db.Guilds
            .Where(item => item.GuildId == membership.GuildId)
            .ExecuteUpdateAsync(setters => setters.SetProperty(item => item.Treasury, item => item.Treasury + amount),
                cancellationToken);

        await db.GuildMembers
            .Where(item => item.PlayerId == PlayerId)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(item => item.ContributedGold, item => item.ContributedGold + amount),
                cancellationToken);

        await transaction.CommitAsync(cancellationToken);
    }

    public async Task LeaveAsync(CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        var membership = await LockMyMembershipAsync(cancellationToken);

        if (membership.Rank == Ranks.Leader)
        {
            var memberCount = await db.GuildMembers.CountAsync(
                member => member.GuildId == membership.GuildId, cancellationToken);

            if (memberCount > 1)
            {
                throw new BadRequestException("Leader phải nhường chức trước khi rời bang.");
            }

            throw new BadRequestException("Bạn là thành viên duy nhất, hãy giải tán bang thay vì rời bang.");
        }

        db.GuildMembers.Remove(membership);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<PendingJoinRequestResponse>> GetPendingRequestsAsync(
        CancellationToken cancellationToken)
    {
        var membership = await RequireMembershipAsync(cancellationToken);

        return await db.JoinRequests
            .AsNoTracking()
            .Where(request => request.GuildId == membership.GuildId && request.Status == RequestStatuses.Pending)
            .OrderBy(request => request.CreatedAt)
            .ThenBy(request => request.RequestId)
            .Select(request => new PendingJoinRequestResponse(
                request.RequestId,
                request.Player.Username,
                request.Player.DisplayName,
                request.CreatedAt))
            .ToListAsync(cancellationToken);
    }

    public async Task ApproveAsync(int requestId, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        var membership = await LockMyMembershipAsync(cancellationToken);
        if (membership.Rank == Ranks.Member)
        {
            throw new ForbiddenException("Bạn không đủ quyền trong bang để thực hiện thao tác này.");
        }

        var guild = await db.Guilds
                .AsNoTracking()
                .FirstOrDefaultAsync(item => item.GuildId == membership.GuildId, cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy bang hội.");

        var joinRequest = await db.JoinRequests.FirstOrDefaultAsync(
            request => request.RequestId == requestId && request.GuildId == membership.GuildId,
            cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy đơn xin gia nhập.");

        if (joinRequest.Status != RequestStatuses.Pending)
        {
            throw new BadRequestException("Đơn xin gia nhập không còn ở trạng thái chờ duyệt.");
        }

        var requester = (await LockPlayerAsync(joinRequest.PlayerId, cancellationToken)).FirstOrDefault()
            ?? throw new NotFoundException("Không tìm thấy người chơi gửi đơn.");

        if (await db.GuildMembers.AnyAsync(member => member.PlayerId == requester.PlayerId, cancellationToken))
        {
            throw new BadRequestException("Người chơi này đã thuộc một bang khác.");
        }

        var memberCount = await db.GuildMembers.CountAsync(
            member => member.GuildId == membership.GuildId, cancellationToken);
        if (memberCount >= guild.MaxMembers)
        {
            throw new BadRequestException("Bang đã đủ thành viên.");
        }

        joinRequest.Status = RequestStatuses.Accepted;
        joinRequest.HandledAt = DateTime.UtcNow;

        db.GuildMembers.Add(new GuildMember
        {
            PlayerId = requester.PlayerId,
            GuildId = membership.GuildId,
            Rank = Ranks.Member,
            ContributedGold = 0,
            JoinedAt = DateTime.UtcNow
        });

        try
        {
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is MySqlException { Number: 1062 })
        {
            throw new BadRequestException("Người chơi này đã thuộc một bang khác.");
        }
    }

    public async Task RejectAsync(int requestId, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        var membership = await LockMyMembershipAsync(cancellationToken);
        if (membership.Rank == Ranks.Member)
        {
            throw new ForbiddenException("Bạn không đủ quyền trong bang để thực hiện thao tác này.");
        }

        var joinRequest = await db.JoinRequests.FirstOrDefaultAsync(
            request => request.RequestId == requestId && request.GuildId == membership.GuildId,
            cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy đơn xin gia nhập.");

        if (joinRequest.Status != RequestStatuses.Pending)
        {
            throw new BadRequestException("Đơn xin gia nhập không còn ở trạng thái chờ duyệt.");
        }

        joinRequest.Status = RequestStatuses.Rejected;
        joinRequest.HandledAt = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task KickAsync(int playerId, CancellationToken cancellationToken)
    {
        if (playerId == PlayerId)
        {
            throw new BadRequestException("Bạn không thể tự đuổi mình.");
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        var membership = await LockMyMembershipAsync(cancellationToken);
        if (membership.Rank == Ranks.Member)
        {
            throw new ForbiddenException("Bạn không đủ quyền trong bang để thực hiện thao tác này.");
        }

        if ((await LockPlayerAsync(playerId, cancellationToken)).Count == 0)
        {
            throw new NotFoundException("Không tìm thấy thành viên trong bang.");
        }

        var target = await db.GuildMembers.FirstOrDefaultAsync(
            member => member.PlayerId == playerId && member.GuildId == membership.GuildId,
            cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy thành viên trong bang.");

        if (target.Rank == Ranks.Leader)
        {
            throw new ForbiddenException("Không thể đuổi Leader.");
        }

        if (membership.Rank == Ranks.Officer && target.Rank != Ranks.Member)
        {
            throw new ForbiddenException("Bạn không đủ quyền trong bang để thực hiện thao tác này.");
        }

        db.GuildMembers.Remove(target);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task UpdateGuildAsync(UpdateGuildRequest request, CancellationToken cancellationToken)
    {
        var membership = await RequireMembershipAsync(cancellationToken);

        var guildName = request.GuildName.Trim();
        if (guildName.Length == 0)
        {
            throw new BadRequestException("Tên bang là bắt buộc.");
        }

        if (request.MaxMembers is < 10 or > 50)
        {
            throw new BadRequestException("MaxMembers phải nằm trong khoảng 10 đến 50.");
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        if ((await LockGuildAsync(membership.GuildId, cancellationToken)).Count == 0)
        {
            throw new NotFoundException("Không tìm thấy bang hội.");
        }

        var memberCount = await db.GuildMembers.CountAsync(
            member => member.GuildId == membership.GuildId, cancellationToken);
        if (request.MaxMembers < memberCount)
        {
            throw new BadRequestException("MaxMembers không được nhỏ hơn số thành viên hiện tại.");
        }

        var duplicated = await db.Guilds.AnyAsync(
            guild => guild.GuildId != membership.GuildId && guild.GuildName == guildName,
            cancellationToken);
        if (duplicated)
        {
            throw new ConflictException("Tên bang đã tồn tại.");
        }

        var guild = await db.Guilds.FirstAsync(item => item.GuildId == membership.GuildId, cancellationToken);
        guild.GuildName = guildName;
        guild.MaxMembers = request.MaxMembers;

        try
        {
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is MySqlException { Number: 1062 })
        {
            throw new ConflictException("Tên bang đã tồn tại.");
        }
    }

    public async Task PromoteAsync(int playerId, CancellationToken cancellationToken)
    {
        if (playerId == PlayerId)
        {
            throw new BadRequestException("Không thể thăng chức cho chính mình.");
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        var membership = await LockMyMembershipAsync(cancellationToken);
        if (membership.Rank != Ranks.Leader)
        {
            throw new ForbiddenException("Bạn không đủ quyền trong bang để thực hiện thao tác này.");
        }

        var target = await db.GuildMembers.FirstOrDefaultAsync(
            member => member.PlayerId == playerId && member.GuildId == membership.GuildId,
            cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy thành viên trong bang.");

        if (target.Rank != Ranks.Member)
        {
            throw new BadRequestException("Chỉ có thể thăng chức cho thành viên có Rank Member.");
        }

        var officerCount = await db.GuildMembers.CountAsync(
            member => member.GuildId == membership.GuildId && member.Rank == Ranks.Officer,
            cancellationToken);
        if (officerCount >= MaxOfficers)
        {
            throw new BadRequestException("Bang đã có tối đa 3 Officer.");
        }

        target.Rank = Ranks.Officer;
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task DemoteAsync(int playerId, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        var membership = await LockMyMembershipAsync(cancellationToken);
        if (membership.Rank != Ranks.Leader)
        {
            throw new ForbiddenException("Bạn không đủ quyền trong bang để thực hiện thao tác này.");
        }

        var target = await db.GuildMembers.FirstOrDefaultAsync(
            member => member.PlayerId == playerId && member.GuildId == membership.GuildId,
            cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy thành viên trong bang.");

        if (target.Rank != Ranks.Officer)
        {
            throw new BadRequestException("Chỉ có thể giáng chức thành viên có Rank Officer.");
        }

        target.Rank = Ranks.Member;
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task TransferLeaderAsync(int playerId, CancellationToken cancellationToken)
    {
        if (playerId == PlayerId)
        {
            throw new BadRequestException("Không thể nhường chức Leader cho chính mình.");
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        var membership = await LockMyMembershipAsync(cancellationToken);
        if (membership.Rank != Ranks.Leader)
        {
            throw new ForbiddenException("Bạn không đủ quyền trong bang để thực hiện thao tác này.");
        }

        var target = await db.GuildMembers.FirstOrDefaultAsync(
            member => member.PlayerId == playerId && member.GuildId == membership.GuildId,
            cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy thành viên trong bang.");

        membership.Rank = Ranks.Member;
        target.Rank = Ranks.Leader;
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task DissolveAsync(CancellationToken cancellationToken)
    {
        var membership = await RequireMembershipAsync(cancellationToken);

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        var guild = (await LockGuildAsync(membership.GuildId, cancellationToken)).FirstOrDefault()
            ?? throw new NotFoundException("Không tìm thấy bang hội.");

        var memberCount = await db.GuildMembers.CountAsync(
            member => member.GuildId == membership.GuildId, cancellationToken);
        if (memberCount > 1)
        {
            throw new BadRequestException("Bang còn thành viên khác, không thể giải tán.");
        }

        var leader = (await LockPlayerAsync(PlayerId, cancellationToken)).FirstOrDefault()
            ?? throw new NotFoundException("Không tìm thấy tài khoản.");

        if ((long)leader.Gold + guild.Treasury > int.MaxValue)
        {
            throw new BadRequestException("Gold của bạn vượt quá giới hạn khi nhận lại quỹ bang.");
        }

        await db.JoinRequests
            .Where(request => request.GuildId == membership.GuildId && request.Status == RequestStatuses.Pending)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(request => request.Status, RequestStatuses.Rejected)
                    .SetProperty(request => request.HandledAt, DateTime.UtcNow),
                cancellationToken);

        await db.Players
            .Where(player => player.PlayerId == PlayerId)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(player => player.Gold, player => player.Gold + guild.Treasury),
                cancellationToken);

        await db.GuildMembers
            .Where(member => member.PlayerId == PlayerId)
            .ExecuteDeleteAsync(cancellationToken);

        await db.Guilds
            .Where(item => item.GuildId == membership.GuildId)
            .ExecuteDeleteAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);
    }
}
