using Isp.Application.Common.Models;
using Isp.Application.Features.Clients;
using Isp.Domain.Constants;
using Isp.Domain.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Isp.API.Controllers;

[ApiController]
[Route("api/clients")]
[Authorize]
public sealed class ClientsController(ClientService clientService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResult<ClientDto>>> GetPaged([FromQuery] ClientQuery query, CancellationToken cancellationToken) =>
        Ok(await clientService.GetPagedAsync(query, cancellationToken));

    [HttpGet("by-identification/{identification}")]
    public async Task<ActionResult<ClientDto>> GetByIdentification(string identification, CancellationToken cancellationToken) =>
        Ok(await clientService.GetByIdentificationAsync(identification, cancellationToken));

    [HttpGet("bulk-template")]
    [Authorize(Roles = RoleNames.Cajero + "," + RoleNames.Admin)]
    public IActionResult DownloadBulkTemplate()
    {
        var file = clientService.GetBulkTemplate();
        return File(file.Content, file.ContentType, file.FileName);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ClientDto>> GetById(int id, CancellationToken cancellationToken) =>
        Ok(await clientService.GetByIdAsync(id, cancellationToken));

    [HttpPost]
    [Authorize(Roles = RoleNames.Cajero + "," + RoleNames.Admin)]
    public async Task<ActionResult<ClientDto>> Create([FromBody] SaveClientRequest request, CancellationToken cancellationToken)
    {
        var created = await clientService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.ClientId }, created);
    }

    [HttpPost("bulk")]
    [Authorize(Roles = RoleNames.Cajero + "," + RoleNames.Admin)]
    public async Task<ActionResult<BulkImportResult>> BulkImport(IFormFile? file, CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0)
        {
            throw new BusinessRuleException("Debe adjuntar un archivo .xlsx o .csv con registros.");
        }

        await using var stream = file.OpenReadStream();
        return Ok(await clientService.BulkImportAsync(stream, file.FileName, cancellationToken));
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = RoleNames.Cajero + "," + RoleNames.Admin)]
    public async Task<ActionResult<ClientDto>> Update(int id, [FromBody] SaveClientRequest request, CancellationToken cancellationToken) =>
        Ok(await clientService.UpdateAsync(id, request, cancellationToken));

    [HttpPatch("{id:int}/status")]
    [Authorize(Roles = RoleNames.Cajero + "," + RoleNames.Admin)]
    public async Task<ActionResult<ClientDto>> ChangeStatus(int id, [FromBody] ChangeClientStatusRequest request, CancellationToken cancellationToken) =>
        Ok(await clientService.ChangeStatusAsync(id, request, cancellationToken));

    [HttpDelete("{id:int}")]
    [Authorize(Roles = RoleNames.Cajero + "," + RoleNames.Admin)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        await clientService.DeleteAsync(id, cancellationToken);
        return NoContent();
    }
}
