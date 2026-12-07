using GuildApi.Common;
using GuildApi.Dtos;
using GuildApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GuildApi.Controllers;

[ApiController]
[Route("api/my-guild")]
public sealed class MyGuildController(IGuildService guildService) : ControllerBase
{
    [HttpGet("members")]
    [Authorize(Policy = "GuildMember")]
    [ProducesResponseType<IReadOnlyList<MemberResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IReadOnlyList<MemberResponse>>> GetMembers(CancellationToken cancellationToken) =>
        Ok(await guildService.GetMembersAsync(cancellationToken));

    [HttpPost("contributions")]
    [Authorize(Policy = "GuildMember")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Contribute(ContributionRequest request, CancellationToken cancellationToken)
    {
        await guildService.ContributeAsync(request.Amount, cancellationToken);
        return NoContent();
    }

    [HttpPost("leave")]
    [Authorize(Policy = "GuildMember")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Leave(CancellationToken cancellationToken)
    {
        await guildService.LeaveAsync(cancellationToken);
        return NoContent();
    }

    [HttpGet("join-requests")]
    [Authorize(Policy = "GuildOfficer")]
    [ProducesResponseType<IReadOnlyList<PendingJoinRequestResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IReadOnlyList<PendingJoinRequestResponse>>> GetPendingRequests(
        CancellationToken cancellationToken) =>
        Ok(await guildService.GetPendingRequestsAsync(cancellationToken));

    [HttpPost("join-requests/{requestId:int}/approve")]
    [Authorize(Policy = "GuildOfficer")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Approve(int requestId, CancellationToken cancellationToken)
    {
        await guildService.ApproveAsync(requestId, cancellationToken);
        return NoContent();
    }

    [HttpPost("join-requests/{requestId:int}/reject")]
    [Authorize(Policy = "GuildOfficer")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Reject(int requestId, CancellationToken cancellationToken)
    {
        await guildService.RejectAsync(requestId, cancellationToken);
        return NoContent();
    }

    [HttpDelete("members/{playerId:int}")]
    [Authorize(Policy = "GuildOfficer")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Kick(int playerId, CancellationToken cancellationToken)
    {
        await guildService.KickAsync(playerId, cancellationToken);
        return NoContent();
    }

    [HttpPut]
    [Authorize(Policy = "GuildLeader")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateGuild(UpdateGuildRequest request, CancellationToken cancellationToken)
    {
        await guildService.UpdateGuildAsync(request, cancellationToken);
        return NoContent();
    }

    [HttpPost("members/{playerId:int}/promote")]
    [Authorize(Policy = "GuildLeader")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Promote(int playerId, CancellationToken cancellationToken)
    {
        await guildService.PromoteAsync(playerId, cancellationToken);
        return NoContent();
    }

    [HttpPost("members/{playerId:int}/demote")]
    [Authorize(Policy = "GuildLeader")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Demote(int playerId, CancellationToken cancellationToken)
    {
        await guildService.DemoteAsync(playerId, cancellationToken);
        return NoContent();
    }

    [HttpPost("transfer-leader")]
    [Authorize(Policy = "GuildLeader")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> TransferLeader(
        [FromBody] TransferLeaderRequest request,
        CancellationToken cancellationToken)
    {
        await guildService.TransferLeaderAsync(request.PlayerId, cancellationToken);
        return NoContent();
    }

    [HttpDelete]
    [Authorize(Policy = "GuildLeader")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Dissolve(CancellationToken cancellationToken)
    {
        await guildService.DissolveAsync(cancellationToken);
        return NoContent();
    }
}
