using Isp.Application.Common.Interfaces;
using Isp.Application.Features.Menus;
using Isp.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Isp.API.Controllers;

[ApiController]
[Route("api/menus")]
[Authorize]
public sealed class MenusController(MenuService menuService, ICurrentUserService currentUser) : ControllerBase
{
    [HttpGet("my-menu")]
    public async Task<ActionResult<IReadOnlyList<MenuItemDto>>> GetMyMenu(CancellationToken cancellationToken) =>
        Ok(await menuService.GetMyMenuAsync(currentUser.Role, cancellationToken));

    [HttpGet]
    [Authorize(Roles = RoleNames.Admin)]
    public async Task<ActionResult<IReadOnlyList<MenuDto>>> GetAll(CancellationToken cancellationToken) =>
        Ok(await menuService.GetAllAsync(cancellationToken));

    [HttpGet("{id:int}")]
    [Authorize(Roles = RoleNames.Admin)]
    public async Task<ActionResult<MenuDto>> GetById(int id, CancellationToken cancellationToken) =>
        Ok(await menuService.GetByIdAsync(id, cancellationToken));

    [HttpPost]
    [Authorize(Roles = RoleNames.Admin)]
    public async Task<ActionResult<MenuDto>> Create([FromBody] SaveMenuRequest request, CancellationToken cancellationToken)
    {
        var created = await menuService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.MenuId }, created);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = RoleNames.Admin)]
    public async Task<ActionResult<MenuDto>> Update(int id, [FromBody] SaveMenuRequest request, CancellationToken cancellationToken) =>
        Ok(await menuService.UpdateAsync(id, request, cancellationToken));

    [HttpDelete("{id:int}")]
    [Authorize(Roles = RoleNames.Admin)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        await menuService.DeleteAsync(id, cancellationToken);
        return NoContent();
    }
}
