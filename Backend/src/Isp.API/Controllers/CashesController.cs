using Isp.Application.Features.Cashes;
using Isp.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Isp.API.Controllers;

[ApiController]
[Route("api/cashes")]
[Authorize]
public sealed class CashesController(CashService cashService) : ControllerBase
{
    [HttpGet]
    [Authorize(Roles = RoleNames.AdminOrGestor)]
    public async Task<ActionResult<IReadOnlyList<CashDto>>> GetAll(CancellationToken cancellationToken) =>
        Ok(await cashService.GetAllAsync(cancellationToken));

    [HttpGet("my-cashes")]
    [Authorize(Roles = RoleNames.Cajero)]
    public async Task<ActionResult<IReadOnlyList<MyCashDto>>> GetMyCashes(CancellationToken cancellationToken) =>
        Ok(await cashService.GetMyCashesAsync(cancellationToken));

    [HttpGet("{id:int}")]
    [Authorize(Roles = RoleNames.AdminOrGestor)]
    public async Task<ActionResult<CashDto>> GetById(int id, CancellationToken cancellationToken) =>
        Ok(await cashService.GetByIdAsync(id, cancellationToken));

    [HttpPost]
    [Authorize(Roles = RoleNames.AdminOrGestor)]
    public async Task<ActionResult<CashDto>> Create([FromBody] SaveCashRequest request, CancellationToken cancellationToken)
    {
        var created = await cashService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.CashId }, created);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = RoleNames.AdminOrGestor)]
    public async Task<ActionResult<CashDto>> Update(int id, [FromBody] SaveCashRequest request, CancellationToken cancellationToken) =>
        Ok(await cashService.UpdateAsync(id, request, cancellationToken));

    [HttpDelete("{id:int}")]
    [Authorize(Roles = RoleNames.Admin)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        await cashService.DeleteAsync(id, cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:int}/cashiers")]
    [Authorize(Roles = RoleNames.AdminOrGestor)]
    public async Task<ActionResult<CashDto>> AssignCashier(int id, [FromBody] AssignCashierRequest request, CancellationToken cancellationToken) =>
        Ok(await cashService.AssignCashierAsync(id, request, cancellationToken));

    [HttpDelete("{id:int}/cashiers/{userId:int}")]
    [Authorize(Roles = RoleNames.AdminOrGestor)]
    public async Task<ActionResult<CashDto>> UnassignCashier(int id, int userId, CancellationToken cancellationToken) =>
        Ok(await cashService.UnassignCashierAsync(id, userId, cancellationToken));

    [HttpPost("{id:int}/open")]
    [Authorize(Roles = RoleNames.Cajero)]
    public async Task<ActionResult<MyCashDto>> Open(int id, CancellationToken cancellationToken) =>
        Ok(await cashService.OpenAsync(id, cancellationToken));

    [HttpPost("{id:int}/close")]
    [Authorize(Roles = RoleNames.Cajero)]
    public async Task<ActionResult<MyCashDto>> Close(int id, CancellationToken cancellationToken) =>
        Ok(await cashService.CloseAsync(id, cancellationToken));
}
