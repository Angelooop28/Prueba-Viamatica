using FluentValidation;
using Isp.Application.Common.Interfaces;
using Isp.Domain.Constants;
using Isp.Domain.Entities;
using Isp.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace Isp.Application.Features.Cashes;

public sealed record CashierRefDto(int UserId, string Username);

public sealed record CashDto(
    int CashId,
    string CashDescription,
    bool Active,
    int? ActiveUserId,
    string? ActiveUsername,
    IReadOnlyList<CashierRefDto> Cashiers);

public sealed record MyCashDto(
    int CashId,
    string CashDescription,
    bool Active,
    bool IsOpenByMe,
    bool IsOpenByOther,
    string? ActiveUsername);

public sealed record SaveCashRequest(string CashDescription, bool Active);

public sealed record AssignCashierRequest(int UserId);

public sealed class SaveCashRequestValidator : AbstractValidator<SaveCashRequest>
{
    public SaveCashRequestValidator()
    {
        RuleFor(x => x.CashDescription).NotEmpty().WithMessage("La descripción de la caja es obligatoria.")
            .MaximumLength(50).WithMessage("La descripción no puede superar 50 caracteres.");
    }
}

public sealed class CashService(
    IAppDbContext db,
    ICurrentUserService currentUser,
    IAuditLogger audit,
    IValidator<SaveCashRequest> validator)
{
    public async Task<IReadOnlyList<CashDto>> GetAllAsync(CancellationToken cancellationToken) =>
        await Project(db.Cashes.AsNoTracking().OrderBy(c => c.CashId)).ToListAsync(cancellationToken);

    public async Task<CashDto> GetByIdAsync(int id, CancellationToken cancellationToken) =>
        await Project(db.Cashes.AsNoTracking().Where(c => c.CashId == id)).FirstOrDefaultAsync(cancellationToken)
        ?? throw new NotFoundException("Caja no encontrada.");

    public async Task<CashDto> CreateAsync(SaveCashRequest request, CancellationToken cancellationToken)
    {
        await validator.ValidateAndThrowAsync(request, cancellationToken);
        var cash = new Cash { CashDescription = request.CashDescription.Trim(), Active = request.Active };
        db.Cashes.Add(cash);
        await db.SaveChangesAsync(cancellationToken);
        audit.Created(nameof(Cash), cash.CashId, request);
        return await GetByIdAsync(cash.CashId, cancellationToken);
    }

    public async Task<CashDto> UpdateAsync(int id, SaveCashRequest request, CancellationToken cancellationToken)
    {
        await validator.ValidateAndThrowAsync(request, cancellationToken);
        var cash = await FindAsync(id, cancellationToken);
        if (!request.Active && cash.ActiveUserId is not null)
        {
            throw new ConflictException("No se puede desactivar una caja que está siendo operada.");
        }

        cash.CashDescription = request.CashDescription.Trim();
        cash.Active = request.Active;
        await db.SaveChangesAsync(cancellationToken);
        audit.Updated(nameof(Cash), id, request);
        return await GetByIdAsync(id, cancellationToken);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken)
    {
        var cash = await FindAsync(id, cancellationToken);
        if (cash.ActiveUserId is not null)
        {
            throw new ConflictException("No se puede eliminar una caja que está siendo operada.");
        }

        await db.UserCashes.Where(uc => uc.CashId == id).ExecuteDeleteAsync(cancellationToken);
        cash.IsDeleted = true;
        await db.SaveChangesAsync(cancellationToken);
        audit.Deleted(nameof(Cash), id);
    }

    public async Task<CashDto> AssignCashierAsync(int cashId, AssignCashierRequest request, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        // Row lock on the cash serializes concurrent assignments, so two gestores cannot both
        // pass the "less than 2 cashiers" check and leave the cash with 3 assignments.
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT 1 FROM cashes WHERE cash_id = {cashId} FOR UPDATE", cancellationToken);

        var cash = await FindAsync(cashId, cancellationToken);
        if (!cash.Active)
        {
            throw new BusinessRuleException("No se pueden asignar cajeros a una caja inactiva.");
        }

        var cashier = await db.Users.AsNoTracking()
            .Where(u => u.UserId == request.UserId)
            .Select(u => new { u.Username, u.StatusId, u.Role.RolName })
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException("Usuario no encontrado.");

        if (cashier.RolName != RoleNames.Cajero)
        {
            throw new BusinessRuleException("Solo se pueden asignar usuarios con rol CAJERO.");
        }

        if (cashier.StatusId != UserStatusCodes.Active)
        {
            throw new BusinessRuleException("El cajero debe estar en estado activo para ser asignado.");
        }

        var assigned = await db.UserCashes.Where(uc => uc.CashId == cashId).Select(uc => uc.UserId).ToListAsync(cancellationToken);
        if (assigned.Contains(request.UserId))
        {
            throw new ConflictException($"El cajero {cashier.Username} ya está asignado a esta caja.");
        }

        if (assigned.Count >= BusinessLimits.MaxCashiersPerCash)
        {
            throw new ConflictException($"La caja ya tiene el máximo de {BusinessLimits.MaxCashiersPerCash} cajeros asignados.");
        }

        db.UserCashes.Add(new UserCash { CashId = cashId, UserId = request.UserId });
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        audit.Created(nameof(UserCash), $"{cashId}-{request.UserId}", new { CashId = cashId, request.UserId });
        return await GetByIdAsync(cashId, cancellationToken);
    }

    public async Task<CashDto> UnassignCashierAsync(int cashId, int userId, CancellationToken cancellationToken)
    {
        var cash = await FindAsync(cashId, cancellationToken);
        if (cash.ActiveUserId == userId)
        {
            throw new ConflictException("El cajero tiene la caja abierta; debe cerrarla antes de ser desasignado.");
        }

        var deleted = await db.UserCashes
            .Where(uc => uc.CashId == cashId && uc.UserId == userId)
            .ExecuteDeleteAsync(cancellationToken);
        if (deleted == 0)
        {
            throw new NotFoundException("El cajero no está asignado a esta caja.");
        }

        audit.Deleted(nameof(UserCash), $"{cashId}-{userId}");
        return await GetByIdAsync(cashId, cancellationToken);
    }

    public async Task<IReadOnlyList<MyCashDto>> GetMyCashesAsync(CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        return await db.UserCashes.AsNoTracking()
            .Where(uc => uc.UserId == userId)
            .OrderBy(uc => uc.CashId)
            .Select(uc => new MyCashDto(
                uc.Cash.CashId,
                uc.Cash.CashDescription,
                uc.Cash.Active,
                uc.Cash.ActiveUserId == userId,
                uc.Cash.ActiveUserId != null && uc.Cash.ActiveUserId != userId,
                uc.Cash.ActiveUser != null ? uc.Cash.ActiveUser.Username : null))
            .ToListAsync(cancellationToken);
    }

    public async Task<MyCashDto> OpenAsync(int cashId, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        var isAssigned = await db.UserCashes.AnyAsync(uc => uc.CashId == cashId && uc.UserId == userId, cancellationToken);
        if (!isAssigned)
        {
            throw new ForbiddenException("No tiene asignada esta caja.");
        }

        var otherOpen = await db.Cashes.AsNoTracking()
            .Where(c => c.ActiveUserId == userId && c.CashId != cashId)
            .Select(c => c.CashDescription)
            .FirstOrDefaultAsync(cancellationToken);
        if (otherOpen is not null)
        {
            throw new ConflictException($"Ya tiene abierta la caja '{otherOpen}'. Ciérrela antes de abrir otra.");
        }

        // Conditional UPDATE is the concurrency gate: only one cashier can move active_user_id
        // from NULL to their id. PostgreSQL row locking makes the second concurrent attempt
        // re-evaluate the WHERE clause and affect zero rows.
        var affected = await db.Cashes
            .Where(c => c.CashId == cashId && c.Active && (c.ActiveUserId == null || c.ActiveUserId == userId))
            .ExecuteUpdateAsync(s => s.SetProperty(c => c.ActiveUserId, userId), cancellationToken);

        if (affected == 0)
        {
            var holder = await db.Cashes.AsNoTracking()
                .Where(c => c.CashId == cashId)
                .Select(c => new { c.Active, Username = c.ActiveUser != null ? c.ActiveUser.Username : null })
                .FirstOrDefaultAsync(cancellationToken)
                ?? throw new NotFoundException("Caja no encontrada.");

            throw holder.Active
                ? new ConflictException($"La caja está siendo operada por el cajero {holder.Username}. Espere a que la cierre.")
                : new BusinessRuleException("La caja se encuentra inactiva.");
        }

        await transaction.CommitAsync(cancellationToken);
        audit.Updated(nameof(Cash), cashId, new { Action = "Open", User = currentUser.Username });
        return await GetMyCashAsync(cashId, cancellationToken);
    }

    public async Task<MyCashDto> CloseAsync(int cashId, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        var affected = await db.Cashes
            .Where(c => c.CashId == cashId && c.ActiveUserId == userId)
            .ExecuteUpdateAsync(s => s.SetProperty(c => c.ActiveUserId, (int?)null), cancellationToken);

        if (affected == 0)
        {
            throw new ConflictException("No tiene esta caja abierta.");
        }

        audit.Updated(nameof(Cash), cashId, new { Action = "Close", User = currentUser.Username });
        return await GetMyCashAsync(cashId, cancellationToken);
    }

    /// <summary>Devuelve la caja abierta por el cajero actual o lanza una excepción si no tiene ninguna.</summary>
    public async Task<int> RequireOpenCashAsync(CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        var cashId = await db.Cashes.AsNoTracking()
            .Where(c => c.ActiveUserId == userId)
            .Select(c => (int?)c.CashId)
            .FirstOrDefaultAsync(cancellationToken);

        return cashId ?? throw new BusinessRuleException("Debe abrir una caja antes de realizar operaciones.");
    }

    private async Task<MyCashDto> GetMyCashAsync(int cashId, CancellationToken cancellationToken)
    {
        var all = await GetMyCashesAsync(cancellationToken);
        return all.FirstOrDefault(c => c.CashId == cashId) ?? throw new NotFoundException("Caja no encontrada.");
    }

    private async Task<Cash> FindAsync(int id, CancellationToken cancellationToken) =>
        await db.Cashes.FirstOrDefaultAsync(c => c.CashId == id, cancellationToken)
        ?? throw new NotFoundException("Caja no encontrada.");

    private static IQueryable<CashDto> Project(IQueryable<Cash> cashes) => cashes.Select(c => new CashDto(
        c.CashId,
        c.CashDescription,
        c.Active,
        c.ActiveUserId,
        c.ActiveUser != null ? c.ActiveUser.Username : null,
        c.UserCashes.Select(uc => new CashierRefDto(uc.UserId, uc.User.Username)).ToList()));
}
