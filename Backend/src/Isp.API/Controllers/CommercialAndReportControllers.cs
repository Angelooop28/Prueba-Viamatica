using Isp.Application.Common.Models;
using Isp.Application.Features.Contracts;
using Isp.Application.Features.Payments;
using Isp.Application.Features.Reporting;
using Isp.Domain.Constants;
using Isp.Domain.ReadModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Isp.API.Controllers;

[ApiController]
[Route("api/contracts")]
[Authorize]
public sealed class ContractsController(ContractService contractService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResult<ContractDto>>> GetPaged([FromQuery] ContractQuery query, CancellationToken cancellationToken) =>
        Ok(await contractService.GetPagedAsync(query, cancellationToken));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ContractDto>> GetById(int id, CancellationToken cancellationToken) =>
        Ok(await contractService.GetByIdAsync(id, cancellationToken));

    [HttpPost]
    [Authorize(Roles = RoleNames.Cajero)]
    public async Task<ActionResult<ContractDto>> Hire([FromBody] HireServiceRequest request, CancellationToken cancellationToken)
    {
        var created = await contractService.HireAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.ContractId }, created);
    }

    [HttpPost("{id:int}/change-service")]
    [Authorize(Roles = RoleNames.Cajero)]
    public async Task<ActionResult<ContractDto>> ChangeService(int id, [FromBody] ChangeServiceRequest request, CancellationToken cancellationToken) =>
        Ok(await contractService.ChangeServiceAsync(id, request, cancellationToken));

    [HttpPost("{id:int}/cancel")]
    [Authorize(Roles = RoleNames.Cajero)]
    public async Task<ActionResult<ContractDto>> Cancel(int id, CancellationToken cancellationToken) =>
        Ok(await contractService.CancelAsync(id, cancellationToken));

    [HttpPatch("{id:int}/payment-method")]
    [Authorize(Roles = RoleNames.Cajero)]
    public async Task<ActionResult<ContractDto>> ChangePaymentMethod(int id, [FromBody] ChangePaymentMethodRequest request, CancellationToken cancellationToken) =>
        Ok(await contractService.ChangePaymentMethodAsync(id, request, cancellationToken));

    [HttpDelete("{id:int}")]
    [Authorize(Roles = RoleNames.Cajero + "," + RoleNames.Admin)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        await contractService.DeleteAsync(id, cancellationToken);
        return NoContent();
    }
}

[ApiController]
[Route("api/payments")]
[Authorize]
public sealed class PaymentsController(PaymentService paymentService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResult<PaymentDto>>> GetPaged([FromQuery] PaymentQuery query, CancellationToken cancellationToken) =>
        Ok(await paymentService.GetPagedAsync(query, cancellationToken));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<PaymentDto>> GetById(int id, CancellationToken cancellationToken) =>
        Ok(await paymentService.GetByIdAsync(id, cancellationToken));

    [HttpPost]
    [Authorize(Roles = RoleNames.Cajero)]
    public async Task<ActionResult<PaymentDto>> Create([FromBody] CreatePaymentRequest request, CancellationToken cancellationToken)
    {
        var created = await paymentService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.PaymentId }, created);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = RoleNames.Cajero + "," + RoleNames.Admin)]
    public async Task<ActionResult<PaymentDto>> Update(int id, [FromBody] UpdatePaymentRequest request, CancellationToken cancellationToken) =>
        Ok(await paymentService.UpdateAsync(id, request, cancellationToken));

    [HttpDelete("{id:int}")]
    [Authorize(Roles = RoleNames.Cajero + "," + RoleNames.Admin)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        await paymentService.DeleteAsync(id, cancellationToken);
        return NoContent();
    }
}

[ApiController]
[Route("api/reports")]
[Authorize]
public sealed class ReportsController(ReportingService reportingService) : ControllerBase
{
    [HttpGet("welcome")]
    public async Task<ActionResult<WelcomeDto>> GetWelcome(CancellationToken cancellationToken) =>
        Ok(await reportingService.GetWelcomeAsync(cancellationToken));

    [HttpGet("dashboard")]
    [Authorize(Roles = RoleNames.Admin)]
    public async Task<ActionResult<DashboardMetrics>> GetDashboard([FromQuery] DashboardQuery query, CancellationToken cancellationToken) =>
        Ok(await reportingService.GetDashboardAsync(query, cancellationToken));
}
