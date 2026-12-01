using FluentValidation;
using Isp.Application.Common.Interfaces;
using Isp.Application.Common.Models;
using Isp.Domain.Constants;
using Isp.Domain.Entities;
using Isp.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace Isp.Application.Features.Attentions;

public sealed record AttentionDto(
    int AttentionId,
    int TurnId,
    string TurnCode,
    int? ClientId,
    string? ClientName,
    string AttentionTypeId,
    string AttentionTypeDescription,
    string StatusId,
    string StatusDescription,
    string? Notes,
    DateTime CreatedAt);

public sealed record AttentionQuery : PagedQuery
{
    public int? TurnId { get; init; }
    public int? ClientId { get; init; }
    public string? StatusId { get; init; }
}

public sealed record SaveAttentionRequest(int TurnId, int? ClientId, string AttentionTypeId, string StatusId, string? Notes);

public sealed class SaveAttentionRequestValidator : AbstractValidator<SaveAttentionRequest>
{
    private static readonly string[] Statuses =
        [AttentionStatusCodes.Pending, AttentionStatusCodes.InProgress, AttentionStatusCodes.Attended, AttentionStatusCodes.Cancelled];

    public SaveAttentionRequestValidator()
    {
        RuleFor(x => x.TurnId).GreaterThan(0).WithMessage("El turno es obligatorio.");
        RuleFor(x => x.AttentionTypeId).Matches("^[A-Z]{2}$").WithMessage("El tipo de atención debe tener 2 letras mayúsculas.");
        RuleFor(x => x.StatusId).Must(s => Statuses.Contains(s)).WithMessage("El estado de atención no es válido.");
        RuleFor(x => x.Notes).MaximumLength(500).WithMessage("Las observaciones no pueden superar 500 caracteres.");
    }
}

public sealed class AttentionService(IAppDbContext db, IAuditLogger audit, IValidator<SaveAttentionRequest> validator)
{
    public async Task<PagedResult<AttentionDto>> GetPagedAsync(AttentionQuery query, CancellationToken cancellationToken)
    {
        var attentions = db.Attentions.AsNoTracking();
        if (query.TurnId.HasValue)
        {
            attentions = attentions.Where(a => a.TurnId == query.TurnId.Value);
        }

        if (query.ClientId.HasValue)
        {
            attentions = attentions.Where(a => a.ClientId == query.ClientId.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.StatusId))
        {
            attentions = attentions.Where(a => a.StatusId == query.StatusId);
        }

        return await Project(attentions.OrderByDescending(a => a.CreatedAt)).ToPagedResultAsync(query, cancellationToken);
    }

    public async Task<AttentionDto> GetByIdAsync(int id, CancellationToken cancellationToken) =>
        await Project(db.Attentions.AsNoTracking().Where(a => a.AttentionId == id)).FirstOrDefaultAsync(cancellationToken)
        ?? throw new NotFoundException("Atención no encontrada.");

    public async Task<AttentionDto> CreateAsync(SaveAttentionRequest request, CancellationToken cancellationToken)
    {
        await validator.ValidateAndThrowAsync(request, cancellationToken);
        await EnsureReferencesAsync(request, cancellationToken);

        var attention = new Attention { CreatedAt = DateTime.UtcNow };
        Apply(attention, request);
        db.Attentions.Add(attention);
        await db.SaveChangesAsync(cancellationToken);
        audit.Created(nameof(Attention), attention.AttentionId, request);
        return await GetByIdAsync(attention.AttentionId, cancellationToken);
    }

    public async Task<AttentionDto> UpdateAsync(int id, SaveAttentionRequest request, CancellationToken cancellationToken)
    {
        await validator.ValidateAndThrowAsync(request, cancellationToken);
        await EnsureReferencesAsync(request, cancellationToken);

        var attention = await db.Attentions.FirstOrDefaultAsync(a => a.AttentionId == id, cancellationToken)
            ?? throw new NotFoundException("Atención no encontrada.");
        Apply(attention, request);
        await db.SaveChangesAsync(cancellationToken);
        audit.Updated(nameof(Attention), id, request);
        return await GetByIdAsync(id, cancellationToken);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken)
    {
        var attention = await db.Attentions.FirstOrDefaultAsync(a => a.AttentionId == id, cancellationToken)
            ?? throw new NotFoundException("Atención no encontrada.");
        attention.IsDeleted = true;
        await db.SaveChangesAsync(cancellationToken);
        audit.Deleted(nameof(Attention), id);
    }

    private async Task EnsureReferencesAsync(SaveAttentionRequest request, CancellationToken cancellationToken)
    {
        if (!await db.Turns.AnyAsync(t => t.TurnId == request.TurnId, cancellationToken))
        {
            throw new NotFoundException("Turno no encontrado.");
        }

        if (!await db.AttentionTypes.AnyAsync(t => t.AttentionTypeId == request.AttentionTypeId, cancellationToken))
        {
            throw new NotFoundException("Tipo de atención no encontrado.");
        }

        if (request.ClientId.HasValue && !await db.Clients.AnyAsync(c => c.ClientId == request.ClientId, cancellationToken))
        {
            throw new NotFoundException("Cliente no encontrado.");
        }
    }

    private static void Apply(Attention attention, SaveAttentionRequest request)
    {
        attention.TurnId = request.TurnId;
        attention.ClientId = request.ClientId;
        attention.AttentionTypeId = request.AttentionTypeId;
        attention.StatusId = request.StatusId;
        attention.Notes = request.Notes?.Trim();
    }

    private static IQueryable<AttentionDto> Project(IQueryable<Attention> attentions) => attentions.Select(a => new AttentionDto(
        a.AttentionId,
        a.TurnId,
        a.Turn.Description,
        a.ClientId,
        a.Client != null ? a.Client.Name + " " + a.Client.Lastname : null,
        a.AttentionTypeId,
        a.AttentionType.Description,
        a.StatusId,
        a.Status.Description,
        a.Notes,
        a.CreatedAt));
}
