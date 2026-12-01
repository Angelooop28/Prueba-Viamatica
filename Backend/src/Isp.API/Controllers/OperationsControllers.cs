using Isp.Application.Common.Models;
using Isp.Application.Features.Attentions;
using Isp.Application.Features.Turns;
using Isp.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Isp.API.Controllers;

[ApiController]
[Route("api/turns")]
[Authorize]
public sealed class TurnsController(TurnService turnService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResult<TurnDto>>> GetPaged([FromQuery] TurnQuery query, CancellationToken cancellationToken) =>
        Ok(await turnService.GetPagedAsync(query, cancellationToken));

    [HttpGet("queue")]
    [Authorize(Roles = RoleNames.Cajero)]
    public async Task<ActionResult<IReadOnlyList<TurnDto>>> GetQueue(CancellationToken cancellationToken) =>
        Ok(await turnService.GetQueueAsync(cancellationToken));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<TurnDto>> GetById(int id, CancellationToken cancellationToken) =>
        Ok(await turnService.GetByIdAsync(id, cancellationToken));

    [HttpPost]
    [Authorize(Roles = RoleNames.AdminOrGestor)]
    public async Task<ActionResult<TurnDto>> Create([FromBody] CreateTurnRequest request, CancellationToken cancellationToken)
    {
        var created = await turnService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.TurnId }, created);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = RoleNames.AdminOrGestor)]
    public async Task<ActionResult<TurnDto>> Update(int id, [FromBody] UpdateTurnRequest request, CancellationToken cancellationToken) =>
        Ok(await turnService.UpdateAsync(id, request, cancellationToken));

    [HttpPost("{id:int}/start")]
    [Authorize(Roles = RoleNames.Cajero)]
    public async Task<ActionResult<TurnDto>> Start(int id, CancellationToken cancellationToken) =>
        Ok(await turnService.StartAsync(id, cancellationToken));

    [HttpPost("{id:int}/complete")]
    [Authorize(Roles = RoleNames.Cajero)]
    public async Task<ActionResult<TurnDto>> Complete(int id, [FromBody] CompleteTurnRequest request, CancellationToken cancellationToken) =>
        Ok(await turnService.CompleteAsync(id, request, cancellationToken));

    [HttpPost("{id:int}/cancel")]
    public async Task<ActionResult<TurnDto>> Cancel(int id, CancellationToken cancellationToken) =>
        Ok(await turnService.CancelAsync(id, cancellationToken));

    [HttpDelete("{id:int}")]
    [Authorize(Roles = RoleNames.AdminOrGestor)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        await turnService.DeleteAsync(id, cancellationToken);
        return NoContent();
    }
}

[ApiController]
[Route("api/attentions")]
[Authorize]
public sealed class AttentionsController(AttentionService attentionService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResult<AttentionDto>>> GetPaged([FromQuery] AttentionQuery query, CancellationToken cancellationToken) =>
        Ok(await attentionService.GetPagedAsync(query, cancellationToken));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<AttentionDto>> GetById(int id, CancellationToken cancellationToken) =>
        Ok(await attentionService.GetByIdAsync(id, cancellationToken));

    [HttpPost]
    [Authorize(Roles = RoleNames.Cajero + "," + RoleNames.Admin)]
    public async Task<ActionResult<AttentionDto>> Create([FromBody] SaveAttentionRequest request, CancellationToken cancellationToken)
    {
        var created = await attentionService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.AttentionId }, created);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = RoleNames.Cajero + "," + RoleNames.Admin)]
    public async Task<ActionResult<AttentionDto>> Update(int id, [FromBody] SaveAttentionRequest request, CancellationToken cancellationToken) =>
        Ok(await attentionService.UpdateAsync(id, request, cancellationToken));

    [HttpDelete("{id:int}")]
    [Authorize(Roles = RoleNames.Admin)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        await attentionService.DeleteAsync(id, cancellationToken);
        return NoContent();
    }
}
