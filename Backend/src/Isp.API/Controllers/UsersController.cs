using Isp.Application.Common.Models;
using Isp.Application.Features.Users;
using Isp.Domain.Constants;
using Isp.Domain.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Isp.API.Controllers;

[ApiController]
[Route("api/users")]
[Authorize]
public sealed class UsersController(UserService userService) : ControllerBase
{
    [HttpGet]
    [Authorize(Roles = RoleNames.Admin)]
    public async Task<ActionResult<PagedResult<UserDto>>> GetPaged([FromQuery] UserQuery query, CancellationToken cancellationToken) =>
        Ok(await userService.GetPagedAsync(query, cancellationToken));

    [HttpGet("my-pending")]
    [Authorize(Roles = RoleNames.AdminOrGestor)]
    public async Task<ActionResult<IReadOnlyList<UserDto>>> GetMyPending(CancellationToken cancellationToken) =>
        Ok(await userService.GetPendingCreatedByMeAsync(cancellationToken));

    [HttpGet("cashiers")]
    [Authorize(Roles = RoleNames.AdminOrGestor)]
    public async Task<ActionResult<IReadOnlyList<UserDto>>> GetCashiers(CancellationToken cancellationToken) =>
        Ok(await userService.GetActiveCashiersAsync(cancellationToken));

    [HttpGet("bulk-template")]
    [Authorize(Roles = RoleNames.AdminOrGestor)]
    public IActionResult DownloadBulkTemplate()
    {
        var file = userService.GetBulkTemplate();
        return File(file.Content, file.ContentType, file.FileName);
    }

    [HttpGet("{id:int}")]
    [Authorize(Roles = RoleNames.Admin)]
    public async Task<ActionResult<UserDto>> GetById(int id, CancellationToken cancellationToken) =>
        Ok(await userService.GetByIdAsync(id, cancellationToken));

    [HttpPost]
    [Authorize(Roles = RoleNames.AdminOrGestor)]
    public async Task<ActionResult<UserDto>> Create([FromBody] CreateUserRequest request, CancellationToken cancellationToken)
    {
        var created = await userService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.UserId }, created);
    }

    [HttpPost("bulk")]
    [Authorize(Roles = RoleNames.Admin)]
    public async Task<ActionResult<BulkImportResult>> BulkImport(IFormFile? file, CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0)
        {
            throw new BusinessRuleException("Debe adjuntar un archivo .xlsx o .csv con registros.");
        }

        await using var stream = file.OpenReadStream();
        return Ok(await userService.BulkImportAsync(stream, file.FileName, cancellationToken));
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = RoleNames.Admin)]
    public async Task<ActionResult<UserDto>> Update(int id, [FromBody] UpdateUserRequest request, CancellationToken cancellationToken) =>
        Ok(await userService.UpdateAsync(id, request, cancellationToken));

    [HttpPatch("{id:int}/status")]
    [Authorize(Roles = RoleNames.Admin)]
    public async Task<ActionResult<UserDto>> ChangeStatus(int id, [FromBody] ChangeUserStatusRequest request, CancellationToken cancellationToken) =>
        Ok(await userService.ChangeStatusAsync(id, request, cancellationToken));

    [HttpPost("{id:int}/approve")]
    [Authorize(Roles = RoleNames.Admin)]
    public async Task<ActionResult<UserDto>> Approve(int id, CancellationToken cancellationToken) =>
        Ok(await userService.ApproveAsync(id, cancellationToken));

    [HttpDelete("{id:int}")]
    [Authorize(Roles = RoleNames.Admin)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        await userService.DeleteAsync(id, cancellationToken);
        return NoContent();
    }
}
