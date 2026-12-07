using GuildApi.Common;
using GuildApi.Dtos;
using GuildApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace GuildApi.Controllers;

[ApiController]
[Route("api/me")]
public sealed class MeController(IAccountService accountService, IGuildService guildService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<MeResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MeResponse>> GetMe(CancellationToken cancellationToken) =>
        Ok(await accountService.GetMeAsync(cancellationToken));

    [HttpPut("password")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> ChangePassword(
        ChangePasswordRequest request,
        CancellationToken cancellationToken)
    {
        await accountService.ChangePasswordAsync(request, cancellationToken);
        return NoContent();
    }

    [HttpGet("join-requests")]
    [ProducesResponseType<IReadOnlyList<MyJoinRequestResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IReadOnlyList<MyJoinRequestResponse>>> GetJoinRequests(
        CancellationToken cancellationToken) =>
        Ok(await guildService.GetMyJoinRequestsAsync(cancellationToken));

    [HttpPost("join-requests/{requestId:int}/cancel")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CancelJoinRequest(int requestId, CancellationToken cancellationToken)
    {
        await guildService.CancelJoinRequestAsync(requestId, cancellationToken);
        return NoContent();
    }
}
