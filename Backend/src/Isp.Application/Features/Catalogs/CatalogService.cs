using FluentValidation;
using Isp.Application.Common.Interfaces;
using Isp.Domain.Constants;
using Isp.Domain.Entities;
using Isp.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace Isp.Application.Features.Catalogs;

public sealed record CatalogItemDto(string Id, string Description);

public sealed record RoleDto(int RolId, string RolName);

public sealed record DeviceDto(int DeviceId, string DeviceName);

public sealed record ServiceDto(int ServiceId, string ServiceName, string ServiceDescription, int SpeedMbps, decimal Price, IReadOnlyList<DeviceDto> Devices);

public sealed record SaveServiceRequest(string ServiceName, string ServiceDescription, int SpeedMbps, decimal Price, IReadOnlyList<string> Devices);

public sealed record PaymentMethodDto(int MethodPaymentId, string Description);

public sealed record SavePaymentMethodRequest(string Description);

public sealed record AttentionTypeDto(string AttentionTypeId, string Description);

public sealed record SaveAttentionTypeRequest(string AttentionTypeId, string Description);

public sealed class SaveServiceRequestValidator : AbstractValidator<SaveServiceRequest>
{
    public SaveServiceRequestValidator()
    {
        RuleFor(x => x.ServiceName).NotEmpty().WithMessage("El nombre del servicio es obligatorio.")
            .MaximumLength(80).WithMessage("El nombre del servicio no puede superar 80 caracteres.");
        RuleFor(x => x.ServiceDescription).NotEmpty().WithMessage("La descripción del servicio es obligatoria.")
            .MaximumLength(250).WithMessage("La descripción no puede superar 250 caracteres.");
        RuleFor(x => x.SpeedMbps).InclusiveBetween(1, 10000).WithMessage("La velocidad debe estar entre 1 y 10000 Mbps.");
        RuleFor(x => x.Price).GreaterThan(0).WithMessage("El precio debe ser mayor a 0.")
            .LessThan(100000).WithMessage("El precio no puede superar 99999.99.");
        RuleForEach(x => x.Devices).NotEmpty().WithMessage("El nombre del equipo no puede estar vacío.")
            .MaximumLength(80).WithMessage("El nombre del equipo no puede superar 80 caracteres.");
    }
}

public sealed class SavePaymentMethodRequestValidator : AbstractValidator<SavePaymentMethodRequest>
{
    public SavePaymentMethodRequestValidator()
    {
        RuleFor(x => x.Description).NotEmpty().WithMessage("La descripción es obligatoria.")
            .MaximumLength(50).WithMessage("La descripción no puede superar 50 caracteres.");
    }
}

public sealed class SaveAttentionTypeRequestValidator : AbstractValidator<SaveAttentionTypeRequest>
{
    public SaveAttentionTypeRequestValidator()
    {
        RuleFor(x => x.AttentionTypeId).NotEmpty().WithMessage("El código es obligatorio.")
            .Matches("^[A-Z]{2}$").WithMessage("El código debe tener exactamente 2 letras mayúsculas.");
        RuleFor(x => x.Description).NotEmpty().WithMessage("La descripción es obligatoria.")
            .MaximumLength(80).WithMessage("La descripción no puede superar 80 caracteres.");
    }
}

public sealed class CatalogService(
    IAppDbContext db,
    IAuditLogger audit,
    IValidator<SaveServiceRequest> serviceValidator,
    IValidator<SavePaymentMethodRequest> paymentMethodValidator,
    IValidator<SaveAttentionTypeRequest> attentionTypeValidator)
{
    public async Task<IReadOnlyList<RoleDto>> GetRolesAsync(CancellationToken cancellationToken) =>
        await db.Roles.AsNoTracking().OrderBy(r => r.RolId).Select(r => new RoleDto(r.RolId, r.RolName)).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<CatalogItemDto>> GetUserStatusesAsync(CancellationToken cancellationToken) =>
        await db.UserStatuses.AsNoTracking().Select(s => new CatalogItemDto(s.StatusId, s.Description)).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<CatalogItemDto>> GetContractStatusesAsync(CancellationToken cancellationToken) =>
        await db.ContractStatuses.AsNoTracking().Select(s => new CatalogItemDto(s.StatusId, s.Description)).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<CatalogItemDto>> GetAttentionStatusesAsync(CancellationToken cancellationToken) =>
        await db.AttentionStatuses.AsNoTracking().Select(s => new CatalogItemDto(s.StatusId, s.Description)).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<ServiceDto>> GetServicesAsync(CancellationToken cancellationToken) =>
        await ProjectServices(db.Services.AsNoTracking().OrderBy(s => s.SpeedMbps)).ToListAsync(cancellationToken);

    public async Task<ServiceDto> GetServiceAsync(int id, CancellationToken cancellationToken) =>
        await ProjectServices(db.Services.AsNoTracking().Where(s => s.ServiceId == id)).FirstOrDefaultAsync(cancellationToken)
        ?? throw new NotFoundException("Servicio no encontrado.");

    public async Task<ServiceDto> CreateServiceAsync(SaveServiceRequest request, CancellationToken cancellationToken)
    {
        await serviceValidator.ValidateAndThrowAsync(request, cancellationToken);
        var service = new Service();
        ApplyService(service, request);
        db.Services.Add(service);
        await db.SaveChangesAsync(cancellationToken);
        audit.Created(nameof(Service), service.ServiceId, request);
        return await GetServiceAsync(service.ServiceId, cancellationToken);
    }

    public async Task<ServiceDto> UpdateServiceAsync(int id, SaveServiceRequest request, CancellationToken cancellationToken)
    {
        await serviceValidator.ValidateAndThrowAsync(request, cancellationToken);
        var service = await db.Services.Include(s => s.Devices).FirstOrDefaultAsync(s => s.ServiceId == id, cancellationToken)
            ?? throw new NotFoundException("Servicio no encontrado.");

        ApplyService(service, request);
        await db.SaveChangesAsync(cancellationToken);
        audit.Updated(nameof(Service), id, request);
        return await GetServiceAsync(id, cancellationToken);
    }

    public async Task DeleteServiceAsync(int id, CancellationToken cancellationToken)
    {
        var service = await db.Services.Include(s => s.Devices).FirstOrDefaultAsync(s => s.ServiceId == id, cancellationToken)
            ?? throw new NotFoundException("Servicio no encontrado.");

        var inUse = await db.Contracts.AnyAsync(c => c.ServiceId == id && (c.StatusId == ContractStatusCodes.Active || c.StatusId == ContractStatusCodes.Renewed), cancellationToken);
        if (inUse)
        {
            throw new ConflictException("El servicio tiene contratos vigentes y no puede eliminarse.");
        }

        service.IsDeleted = true;
        foreach (var device in service.Devices)
        {
            device.IsDeleted = true;
        }

        await db.SaveChangesAsync(cancellationToken);
        audit.Deleted(nameof(Service), id);
    }

    public async Task<IReadOnlyList<PaymentMethodDto>> GetPaymentMethodsAsync(CancellationToken cancellationToken) =>
        await db.PaymentMethods.AsNoTracking().OrderBy(p => p.MethodPaymentId)
            .Select(p => new PaymentMethodDto(p.MethodPaymentId, p.Description)).ToListAsync(cancellationToken);

    public async Task<PaymentMethodDto> GetPaymentMethodAsync(int id, CancellationToken cancellationToken) =>
        await db.PaymentMethods.AsNoTracking().Where(p => p.MethodPaymentId == id)
            .Select(p => new PaymentMethodDto(p.MethodPaymentId, p.Description)).FirstOrDefaultAsync(cancellationToken)
        ?? throw new NotFoundException("Forma de pago no encontrada.");

    public async Task<PaymentMethodDto> CreatePaymentMethodAsync(SavePaymentMethodRequest request, CancellationToken cancellationToken)
    {
        await paymentMethodValidator.ValidateAndThrowAsync(request, cancellationToken);
        var method = new PaymentMethod { Description = request.Description.Trim() };
        db.PaymentMethods.Add(method);
        await db.SaveChangesAsync(cancellationToken);
        audit.Created(nameof(PaymentMethod), method.MethodPaymentId, request);
        return new PaymentMethodDto(method.MethodPaymentId, method.Description);
    }

    public async Task<PaymentMethodDto> UpdatePaymentMethodAsync(int id, SavePaymentMethodRequest request, CancellationToken cancellationToken)
    {
        await paymentMethodValidator.ValidateAndThrowAsync(request, cancellationToken);
        var method = await db.PaymentMethods.FirstOrDefaultAsync(p => p.MethodPaymentId == id, cancellationToken)
            ?? throw new NotFoundException("Forma de pago no encontrada.");
        method.Description = request.Description.Trim();
        await db.SaveChangesAsync(cancellationToken);
        audit.Updated(nameof(PaymentMethod), id, request);
        return new PaymentMethodDto(method.MethodPaymentId, method.Description);
    }

    public async Task DeletePaymentMethodAsync(int id, CancellationToken cancellationToken)
    {
        var method = await db.PaymentMethods.FirstOrDefaultAsync(p => p.MethodPaymentId == id, cancellationToken)
            ?? throw new NotFoundException("Forma de pago no encontrada.");
        method.IsDeleted = true;
        await db.SaveChangesAsync(cancellationToken);
        audit.Deleted(nameof(PaymentMethod), id);
    }

    public async Task<IReadOnlyList<AttentionTypeDto>> GetAttentionTypesAsync(CancellationToken cancellationToken) =>
        await db.AttentionTypes.AsNoTracking().OrderBy(a => a.AttentionTypeId)
            .Select(a => new AttentionTypeDto(a.AttentionTypeId, a.Description)).ToListAsync(cancellationToken);

    public async Task<AttentionTypeDto> GetAttentionTypeAsync(string id, CancellationToken cancellationToken) =>
        await db.AttentionTypes.AsNoTracking().Where(a => a.AttentionTypeId == id)
            .Select(a => new AttentionTypeDto(a.AttentionTypeId, a.Description)).FirstOrDefaultAsync(cancellationToken)
        ?? throw new NotFoundException("Tipo de atención no encontrado.");

    public async Task<AttentionTypeDto> CreateAttentionTypeAsync(SaveAttentionTypeRequest request, CancellationToken cancellationToken)
    {
        await attentionTypeValidator.ValidateAndThrowAsync(request, cancellationToken);
        var exists = await db.AttentionTypes.IgnoreQueryFilters().AnyAsync(a => a.AttentionTypeId == request.AttentionTypeId, cancellationToken);
        if (exists)
        {
            throw new ConflictException($"El tipo de atención {request.AttentionTypeId} ya existe.");
        }

        var type = new AttentionType { AttentionTypeId = request.AttentionTypeId, Description = request.Description.Trim() };
        db.AttentionTypes.Add(type);
        await db.SaveChangesAsync(cancellationToken);
        audit.Created(nameof(AttentionType), type.AttentionTypeId, request);
        return new AttentionTypeDto(type.AttentionTypeId, type.Description);
    }

    public async Task<AttentionTypeDto> UpdateAttentionTypeAsync(string id, SaveAttentionTypeRequest request, CancellationToken cancellationToken)
    {
        await attentionTypeValidator.ValidateAndThrowAsync(request with { AttentionTypeId = id }, cancellationToken);
        var type = await db.AttentionTypes.FirstOrDefaultAsync(a => a.AttentionTypeId == id, cancellationToken)
            ?? throw new NotFoundException("Tipo de atención no encontrado.");
        type.Description = request.Description.Trim();
        await db.SaveChangesAsync(cancellationToken);
        audit.Updated(nameof(AttentionType), id, request);
        return new AttentionTypeDto(type.AttentionTypeId, type.Description);
    }

    public async Task DeleteAttentionTypeAsync(string id, CancellationToken cancellationToken)
    {
        var type = await db.AttentionTypes.FirstOrDefaultAsync(a => a.AttentionTypeId == id, cancellationToken)
            ?? throw new NotFoundException("Tipo de atención no encontrado.");
        type.IsDeleted = true;
        await db.SaveChangesAsync(cancellationToken);
        audit.Deleted(nameof(AttentionType), id);
    }

    private static void ApplyService(Service service, SaveServiceRequest request)
    {
        service.ServiceName = request.ServiceName.Trim();
        service.ServiceDescription = request.ServiceDescription.Trim();
        service.SpeedMbps = request.SpeedMbps;
        service.Price = decimal.Round(request.Price, 2);

        var requested = request.Devices.Select(d => d.Trim()).Where(d => d.Length > 0).Distinct().ToList();
        foreach (var device in service.Devices.Where(d => !requested.Contains(d.DeviceName)))
        {
            device.IsDeleted = true;
        }

        foreach (var name in requested.Where(n => service.Devices.All(d => d.DeviceName != n || d.IsDeleted)))
        {
            service.Devices.Add(new Device { DeviceName = name });
        }
    }

    private static IQueryable<ServiceDto> ProjectServices(IQueryable<Service> services) => services.Select(s => new ServiceDto(
        s.ServiceId,
        s.ServiceName,
        s.ServiceDescription,
        s.SpeedMbps,
        s.Price,
        s.Devices.Where(d => !d.IsDeleted).Select(d => new DeviceDto(d.DeviceId, d.DeviceName)).ToList()));
}
