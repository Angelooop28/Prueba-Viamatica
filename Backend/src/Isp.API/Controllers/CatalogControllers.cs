using Isp.Application.Features.Catalogs;
using Isp.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Isp.API.Controllers;

[ApiController]
[Route("api/catalogs")]
[Authorize]
public sealed class CatalogsController(CatalogService catalogService) : ControllerBase
{
    [HttpGet("roles")]
    public async Task<ActionResult<IReadOnlyList<RoleDto>>> GetRoles(CancellationToken cancellationToken) =>
        Ok(await catalogService.GetRolesAsync(cancellationToken));

    [HttpGet("user-statuses")]
    public async Task<ActionResult<IReadOnlyList<CatalogItemDto>>> GetUserStatuses(CancellationToken cancellationToken) =>
        Ok(await catalogService.GetUserStatusesAsync(cancellationToken));

    [HttpGet("contract-statuses")]
    public async Task<ActionResult<IReadOnlyList<CatalogItemDto>>> GetContractStatuses(CancellationToken cancellationToken) =>
        Ok(await catalogService.GetContractStatusesAsync(cancellationToken));

    [HttpGet("attention-statuses")]
    public async Task<ActionResult<IReadOnlyList<CatalogItemDto>>> GetAttentionStatuses(CancellationToken cancellationToken) =>
        Ok(await catalogService.GetAttentionStatusesAsync(cancellationToken));
}

[ApiController]
[Route("api/services")]
[Authorize]
public sealed class ServicesController(CatalogService catalogService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ServiceDto>>> GetAll(CancellationToken cancellationToken) =>
        Ok(await catalogService.GetServicesAsync(cancellationToken));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ServiceDto>> GetById(int id, CancellationToken cancellationToken) =>
        Ok(await catalogService.GetServiceAsync(id, cancellationToken));

    [HttpPost]
    [Authorize(Roles = RoleNames.Admin)]
    public async Task<ActionResult<ServiceDto>> Create([FromBody] SaveServiceRequest request, CancellationToken cancellationToken)
    {
        var created = await catalogService.CreateServiceAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.ServiceId }, created);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = RoleNames.Admin)]
    public async Task<ActionResult<ServiceDto>> Update(int id, [FromBody] SaveServiceRequest request, CancellationToken cancellationToken) =>
        Ok(await catalogService.UpdateServiceAsync(id, request, cancellationToken));

    [HttpDelete("{id:int}")]
    [Authorize(Roles = RoleNames.Admin)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        await catalogService.DeleteServiceAsync(id, cancellationToken);
        return NoContent();
    }
}

[ApiController]
[Route("api/payment-methods")]
[Authorize]
public sealed class PaymentMethodsController(CatalogService catalogService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<PaymentMethodDto>>> GetAll(CancellationToken cancellationToken) =>
        Ok(await catalogService.GetPaymentMethodsAsync(cancellationToken));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<PaymentMethodDto>> GetById(int id, CancellationToken cancellationToken) =>
        Ok(await catalogService.GetPaymentMethodAsync(id, cancellationToken));

    [HttpPost]
    [Authorize(Roles = RoleNames.Admin)]
    public async Task<ActionResult<PaymentMethodDto>> Create([FromBody] SavePaymentMethodRequest request, CancellationToken cancellationToken)
    {
        var created = await catalogService.CreatePaymentMethodAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.MethodPaymentId }, created);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = RoleNames.Admin)]
    public async Task<ActionResult<PaymentMethodDto>> Update(int id, [FromBody] SavePaymentMethodRequest request, CancellationToken cancellationToken) =>
        Ok(await catalogService.UpdatePaymentMethodAsync(id, request, cancellationToken));

    [HttpDelete("{id:int}")]
    [Authorize(Roles = RoleNames.Admin)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        await catalogService.DeletePaymentMethodAsync(id, cancellationToken);
        return NoContent();
    }
}

[ApiController]
[Route("api/attention-types")]
[Authorize]
public sealed class AttentionTypesController(CatalogService catalogService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<AttentionTypeDto>>> GetAll(CancellationToken cancellationToken) =>
        Ok(await catalogService.GetAttentionTypesAsync(cancellationToken));

    [HttpGet("{id}")]
    public async Task<ActionResult<AttentionTypeDto>> GetById(string id, CancellationToken cancellationToken) =>
        Ok(await catalogService.GetAttentionTypeAsync(id, cancellationToken));

    [HttpPost]
    [Authorize(Roles = RoleNames.Admin)]
    public async Task<ActionResult<AttentionTypeDto>> Create([FromBody] SaveAttentionTypeRequest request, CancellationToken cancellationToken)
    {
        var created = await catalogService.CreateAttentionTypeAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.AttentionTypeId }, created);
    }

    [HttpPut("{id}")]
    [Authorize(Roles = RoleNames.Admin)]
    public async Task<ActionResult<AttentionTypeDto>> Update(string id, [FromBody] SaveAttentionTypeRequest request, CancellationToken cancellationToken) =>
        Ok(await catalogService.UpdateAttentionTypeAsync(id, request, cancellationToken));

    [HttpDelete("{id}")]
    [Authorize(Roles = RoleNames.Admin)]
    public async Task<IActionResult> Delete(string id, CancellationToken cancellationToken)
    {
        await catalogService.DeleteAttentionTypeAsync(id, cancellationToken);
        return NoContent();
    }
}
