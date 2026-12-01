using FluentValidation;
using Isp.Application.Common.Interfaces;
using Isp.Application.Common.Models;
using Isp.Application.Features.Cashes;
using Isp.Domain.Constants;
using Isp.Domain.Entities;
using Isp.Domain.Exceptions;
using Isp.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Isp.Application.Features.Turns;

public sealed class TurnService(
    IAppDbContext db,
    ITurnRepository turnRepository,
    ICurrentUserService currentUser,
    IBusinessClock clock,
    CashService cashService,
    IAuditLogger audit,
    IValidator<CreateTurnRequest> createValidator,
    IValidator<CompleteTurnRequest> completeValidator)
{
    public async Task<PagedResult<TurnDto>> GetPagedAsync(TurnQuery query, CancellationToken cancellationToken)
    {
        var turns = db.Turns.AsNoTracking();

        if (query.Date.HasValue)
        {
            var (start, end) = clock.GetUtcRange(query.Date.Value, query.Date.Value);
            turns = turns.Where(t => t.TurnDate >= start && t.TurnDate < end);
        }

        if (query.CashId.HasValue)
        {
            turns = turns.Where(t => t.CashId == query.CashId.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.StatusId))
        {
            turns = turns.Where(t => t.StatusId == query.StatusId);
        }

        if (!string.IsNullOrWhiteSpace(query.AttentionTypeId))
        {
            turns = turns.Where(t => t.AttentionTypeId == query.AttentionTypeId);
        }

        return await Project(turns.OrderByDescending(t => t.TurnDate)).ToPagedResultAsync(query, cancellationToken);
    }

    public async Task<TurnDto> GetByIdAsync(int id, CancellationToken cancellationToken) =>
        await Project(db.Turns.AsNoTracking().Where(t => t.TurnId == id)).FirstOrDefaultAsync(cancellationToken)
        ?? throw new NotFoundException("Turno no encontrado.");

    public async Task<TurnDto> CreateAsync(CreateTurnRequest request, CancellationToken cancellationToken)
    {
        await createValidator.ValidateAndThrowAsync(request, cancellationToken);

        var hasCashiers = await db.UserCashes.AnyAsync(uc => uc.CashId == request.CashId, cancellationToken);
        if (!hasCashiers)
        {
            throw new BusinessRuleException("La caja seleccionada no tiene cajeros asignados.");
        }

        var turn = await turnRepository.GenerateNextTurnAsync(request.AttentionTypeId, request.CashId, currentUser.UserId, cancellationToken);
        audit.Created(nameof(Turn), turn.TurnId, new { turn.Description, turn.CashId, turn.AttentionTypeId });
        return await GetByIdAsync(turn.TurnId, cancellationToken);
    }

    public async Task<TurnDto> UpdateAsync(int id, UpdateTurnRequest request, CancellationToken cancellationToken)
    {
        var turn = await FindAsync(id, cancellationToken);
        if (turn.StatusId != AttentionStatusCodes.Pending)
        {
            throw new BusinessRuleException("Solo se pueden reasignar turnos pendientes.");
        }

        var cashValid = await db.Cashes.AnyAsync(c => c.CashId == request.CashId && c.Active, cancellationToken);
        if (!cashValid)
        {
            throw new BusinessRuleException("La caja seleccionada no existe o está inactiva.");
        }

        turn.CashId = request.CashId;
        await db.SaveChangesAsync(cancellationToken);
        audit.Updated(nameof(Turn), id, request);
        return await GetByIdAsync(id, cancellationToken);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken)
    {
        var turn = await FindAsync(id, cancellationToken);
        if (turn.StatusId is AttentionStatusCodes.InProgress or AttentionStatusCodes.Attended)
        {
            throw new BusinessRuleException("No se puede eliminar un turno en atención o atendido.");
        }

        turn.IsDeleted = true;
        await db.SaveChangesAsync(cancellationToken);
        audit.Deleted(nameof(Turn), id);
    }

    public async Task<IReadOnlyList<TurnDto>> GetQueueAsync(CancellationToken cancellationToken)
    {
        var cashId = await cashService.RequireOpenCashAsync(cancellationToken);
        var (start, end) = clock.GetUtcRange(clock.Today, clock.Today);

        return await Project(db.Turns.AsNoTracking()
                .Where(t => t.CashId == cashId && t.TurnDate >= start && t.TurnDate < end &&
                            (t.StatusId == AttentionStatusCodes.Pending || t.StatusId == AttentionStatusCodes.InProgress))
                .OrderBy(t => t.TurnDate))
            .ToListAsync(cancellationToken);
    }

    public async Task<TurnDto> StartAsync(int id, CancellationToken cancellationToken)
    {
        var cashId = await cashService.RequireOpenCashAsync(cancellationToken);
        var turn = await FindAsync(id, cancellationToken);

        if (turn.CashId != cashId)
        {
            throw new ForbiddenException("El turno no pertenece a la caja que tiene abierta.");
        }

        if (turn.StatusId != AttentionStatusCodes.Pending)
        {
            throw new BusinessRuleException("El turno ya fue tomado o finalizado.");
        }

        var busy = await db.Turns.AnyAsync(t => t.AttendedByUserId == currentUser.UserId && t.StatusId == AttentionStatusCodes.InProgress, cancellationToken);
        if (busy)
        {
            throw new ConflictException("Ya tiene un turno en atención. Finalícelo antes de tomar otro.");
        }

        turn.StatusId = AttentionStatusCodes.InProgress;
        turn.AttendedByUserId = currentUser.UserId;
        db.Attentions.Add(new Attention
        {
            TurnId = turn.TurnId,
            AttentionTypeId = turn.AttentionTypeId,
            StatusId = AttentionStatusCodes.InProgress,
            CreatedAt = DateTime.UtcNow
        });

        await db.SaveChangesAsync(cancellationToken);
        audit.Updated(nameof(Turn), id, new { Status = AttentionStatusCodes.InProgress, currentUser.Username });
        return await GetByIdAsync(id, cancellationToken);
    }

    public async Task<TurnDto> CompleteAsync(int id, CompleteTurnRequest request, CancellationToken cancellationToken)
    {
        await completeValidator.ValidateAndThrowAsync(request, cancellationToken);
        var turn = await FindOwnInProgressAsync(id, cancellationToken);

        if (request.ClientId.HasValue && !await db.Clients.AnyAsync(c => c.ClientId == request.ClientId, cancellationToken))
        {
            throw new NotFoundException("Cliente no encontrado.");
        }

        turn.StatusId = AttentionStatusCodes.Attended;
        var attention = await db.Attentions
            .Where(a => a.TurnId == id)
            .OrderByDescending(a => a.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);

        if (attention is not null)
        {
            attention.StatusId = AttentionStatusCodes.Attended;
            attention.ClientId = request.ClientId ?? attention.ClientId;
            attention.Notes = request.Notes?.Trim();
        }

        await db.SaveChangesAsync(cancellationToken);
        audit.Updated(nameof(Turn), id, new { Status = AttentionStatusCodes.Attended, request.ClientId });
        return await GetByIdAsync(id, cancellationToken);
    }

    public async Task<TurnDto> CancelAsync(int id, CancellationToken cancellationToken)
    {
        var turn = await FindAsync(id, cancellationToken);
        if (turn.StatusId is AttentionStatusCodes.Attended or AttentionStatusCodes.Cancelled)
        {
            throw new BusinessRuleException("El turno ya fue finalizado.");
        }

        if (currentUser.IsInRole(RoleNames.Cajero) && turn.StatusId == AttentionStatusCodes.InProgress && turn.AttendedByUserId != currentUser.UserId)
        {
            throw new ForbiddenException("El turno está siendo atendido por otro cajero.");
        }

        turn.StatusId = AttentionStatusCodes.Cancelled;
        await db.Attentions
            .Where(a => a.TurnId == id && a.StatusId != AttentionStatusCodes.Attended)
            .ExecuteUpdateAsync(s => s.SetProperty(a => a.StatusId, AttentionStatusCodes.Cancelled), cancellationToken);

        await db.SaveChangesAsync(cancellationToken);
        audit.Updated(nameof(Turn), id, new { Status = AttentionStatusCodes.Cancelled });
        return await GetByIdAsync(id, cancellationToken);
    }

    private async Task<Turn> FindOwnInProgressAsync(int id, CancellationToken cancellationToken)
    {
        var turn = await FindAsync(id, cancellationToken);
        if (turn.StatusId != AttentionStatusCodes.InProgress || turn.AttendedByUserId != currentUser.UserId)
        {
            throw new BusinessRuleException("El turno no está en atención por usted.");
        }

        return turn;
    }

    private async Task<Turn> FindAsync(int id, CancellationToken cancellationToken) =>
        await db.Turns.FirstOrDefaultAsync(t => t.TurnId == id, cancellationToken)
        ?? throw new NotFoundException("Turno no encontrado.");

    private static IQueryable<TurnDto> Project(IQueryable<Turn> turns) => turns.Select(t => new TurnDto(
        t.TurnId,
        t.Description,
        t.TurnDate,
        t.CashId,
        t.Cash.CashDescription,
        t.AttentionTypeId,
        t.AttentionType.Description,
        t.StatusId,
        t.Status.Description,
        t.UserGestorId,
        t.UserGestor.Username,
        t.AttendedByUserId,
        t.AttendedBy != null ? t.AttendedBy.Username : null));
}
