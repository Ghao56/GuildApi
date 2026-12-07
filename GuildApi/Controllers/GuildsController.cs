using GuildApi.Common;
using GuildApi.Dtos;
using GuildApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GuildApi.Controllers;

[ApiController]
[Route("api/guilds")]
public sealed class GuildsController(IGuildService guildService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<PagedResponse<GuildListItemResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<PagedResponse<GuildListItemResponse>>> GetGuilds(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string? keyword = null,
        CancellationToken cancellationToken = default) =>
        Ok(await guildService.GetGuildsAsync(page, pageSize, keyword, cancellationToken));

    [HttpPost]
    [Authorize(Roles = Roles.Player)]
    [ProducesResponseType<GuildListItemResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateGuild(
        CreateGuildRequest request,
        CancellationToken cancellationToken)
    {
        var response = await guildService.CreateGuildAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, response);
    }

    [HttpPost("{guildId:int}/join-requests")]
    [Authorize(Roles = Roles.Player)]
    [ProducesResponseType<MyJoinRequestResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateJoinRequest(int guildId, CancellationToken cancellationToken)
    {
        var response = await guildService.CreateJoinRequestAsync(guildId, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, response);
    }
}
