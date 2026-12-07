using GuildApi.Common;
using GuildApi.Dtos;
using GuildApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GuildApi.Controllers;

[ApiController]
[Route("api/admin/players")]
[Authorize(Roles = Roles.Admin)]
public sealed class AdminPlayersController(IAdminService adminService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<PagedResponse<AdminPlayerResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<PagedResponse<AdminPlayerResponse>>> GetPlayers(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string? keyword = null,
        CancellationToken cancellationToken = default) =>
        Ok(await adminService.GetPlayersAsync(page, pageSize, keyword, cancellationToken));

    [HttpPost("{playerId:int}/lock")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Lock(int playerId, CancellationToken cancellationToken)
    {
        await adminService.SetLockedAsync(playerId, true, cancellationToken);
        return NoContent();
    }

    [HttpPost("{playerId:int}/unlock")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Unlock(int playerId, CancellationToken cancellationToken)
    {
        await adminService.SetLockedAsync(playerId, false, cancellationToken);
        return NoContent();
    }
}
