using FluentValidation;
using Isp.Application.Common.Interfaces;
using Isp.Application.Common.Models;
using Isp.Application.Common.Validation;
using Isp.Domain.Constants;
using Isp.Domain.Entities;
using Isp.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace Isp.Application.Features.Clients;

public sealed class ClientService(
    IAppDbContext db,
    ISpreadsheetService spreadsheet,
    IAuditLogger audit,
    IValidator<SaveClientRequest> validator)
{
    private static readonly string[] BulkHeaders =
        ["name", "lastname", "identification", "email", "phone_number", "address", "reference_address"];

    public async Task<PagedResult<ClientDto>> GetPagedAsync(ClientQuery query, CancellationToken cancellationToken)
    {
        var clients = db.Clients.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().ToLower();
            clients = clients.Where(c =>
                c.Identification.StartsWith(term) ||
                c.Name.ToLower().Contains(term) ||
                c.Lastname.ToLower().Contains(term) ||
                c.Email.ToLower().Contains(term));
        }

        if (query.IsActive.HasValue)
        {
            clients = clients.Where(c => c.IsActive == query.IsActive.Value);
        }

        return await Project(clients.OrderBy(c => c.Lastname).ThenBy(c => c.Name)).ToPagedResultAsync(query, cancellationToken);
    }

    public async Task<ClientDto> GetByIdAsync(int id, CancellationToken cancellationToken) =>
        await Project(db.Clients.AsNoTracking().Where(c => c.ClientId == id)).FirstOrDefaultAsync(cancellationToken)
        ?? throw new NotFoundException("Cliente no encontrado.");

    public async Task<ClientDto> GetByIdentificationAsync(string identification, CancellationToken cancellationToken) =>
        await Project(db.Clients.AsNoTracking().Where(c => c.Identification == identification.Trim())).FirstOrDefaultAsync(cancellationToken)
        ?? throw new NotFoundException($"No existe un cliente con identificación {identification}.");

    public async Task<ClientDto> CreateAsync(SaveClientRequest request, CancellationToken cancellationToken)
    {
        await validator.ValidateAndThrowAsync(request, cancellationToken);
        var client = await CreateEntityAsync(request, cancellationToken);
        return await GetByIdAsync(client.ClientId, cancellationToken);
    }

    public async Task<ClientDto> UpdateAsync(int id, SaveClientRequest request, CancellationToken cancellationToken)
    {
        await validator.ValidateAndThrowAsync(request, cancellationToken);
        var client = await FindAsync(id, cancellationToken);
        await EnsureUniqueIdentificationAsync(request.Identification.Trim(), id, cancellationToken);

        Apply(client, request);
        await db.SaveChangesAsync(cancellationToken);
        audit.Updated(nameof(Client), id, request);
        return await GetByIdAsync(id, cancellationToken);
    }

    public async Task<ClientDto> ChangeStatusAsync(int id, ChangeClientStatusRequest request, CancellationToken cancellationToken)
    {
        var client = await FindAsync(id, cancellationToken);
        client.IsActive = request.IsActive;
        await db.SaveChangesAsync(cancellationToken);
        audit.Updated(nameof(Client), id, request);
        return await GetByIdAsync(id, cancellationToken);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken)
    {
        var client = await FindAsync(id, cancellationToken);
        var hasActiveContracts = await db.Contracts.AnyAsync(
            c => c.ClientId == id && ContractStatusCodes.Operable.Contains(c.StatusId), cancellationToken);
        if (hasActiveContracts)
        {
            throw new ConflictException("El cliente tiene contratos vigentes; cancélelos antes de eliminarlo.");
        }

        client.IsDeleted = true;
        await db.SaveChangesAsync(cancellationToken);
        audit.Deleted(nameof(Client), id);
    }

    /// <summary>Crea el cliente si no existe o actualiza sus datos personales; usado por el proceso de contratación.</summary>
    public async Task<Client> UpsertForContractAsync(SaveClientRequest request, CancellationToken cancellationToken)
    {
        await validator.ValidateAndThrowAsync(request, cancellationToken);
        var identification = request.Identification.Trim();
        var existing = await db.Clients.FirstOrDefaultAsync(c => c.Identification == identification, cancellationToken);

        if (existing is null)
        {
            return await CreateEntityAsync(request, cancellationToken);
        }

        Apply(existing, request);
        existing.IsActive = true;
        await db.SaveChangesAsync(cancellationToken);
        audit.Updated(nameof(Client), existing.ClientId, request);
        return existing;
    }

    public async Task<BulkImportResult> BulkImportAsync(Stream stream, string fileName, CancellationToken cancellationToken)
    {
        var rows = spreadsheet.Read(stream, fileName);
        var errors = new List<BulkImportError>();
        var imported = 0;
        var seen = new HashSet<string>();

        foreach (var row in rows)
        {
            var rawId = NormalizeLeadingZeroId(row.Get("identification", "identificacion", "cedula", "ruc"), minDigits: 10);
            var rawPhone = NormalizeLeadingZeroId(row.Get("phone_number", "phone", "telefono", "celular", "movil"), minDigits: 10);

            var request = new SaveClientRequest(
                row.Get("name", "names", "nombre", "nombres"),
                row.Get("lastname", "last_name", "surname", "apellido", "apellidos"),
                rawId,
                row.Get("email", "correo", "mail"),
                rawPhone,
                row.Get("address", "direccion", "domicilio"),
                row.Get("reference_address", "reference", "referencia", "referenciadireccion"));

            var messages = (await validator.CollectErrorsAsync(request, cancellationToken)).ToList();
            if (messages.Count == 0 && !seen.Add(request.Identification))
            {
                messages.Add("La identificación está repetida dentro del archivo.");
            }

            if (messages.Count > 0)
            {
                errors.Add(new BulkImportError(row.RowNumber, messages));
                continue;
            }

            try
            {
                await CreateEntityAsync(request, cancellationToken);
                imported++;
            }
            catch (DomainException ex)
            {
                errors.Add(new BulkImportError(row.RowNumber, [ex.Message]));
            }
        }

        return new BulkImportResult(rows.Count, imported, errors.Count, errors);
    }

    public FileResultDto GetBulkTemplate()
    {
        var content = spreadsheet.BuildTemplate(BulkHeaders,
        [
            ["María", "Pérez", "0912345678", "maria.perez@correo.com", "0991234567", "Av. 9 de Octubre y Boyacá 123", "Frente al parque Centenario"],
            ["Carlos", "Andrade", "0923456789001", "carlos.andrade@correo.com", "0987654321", "Cdla. Kennedy Norte Mz 5 Villa 8", "Junto a la farmacia del sector"]
        ]);
        return new FileResultDto(content, "plantilla_clientes.xlsx", SpreadsheetTemplates.XlsxContentType);
    }

    // Restores the leading '0' stripped by Excel when an Ecuadorian 10-digit ID or mobile number (9XXXXXXXX) was typed in a numeric cell.
    private static string NormalizeLeadingZeroId(string raw, int minDigits) =>
        raw.Length == minDigits - 1 && raw.All(char.IsDigit) ? "0" + raw : raw;

    private async Task<Client> CreateEntityAsync(SaveClientRequest request, CancellationToken cancellationToken)
    {
        await EnsureUniqueIdentificationAsync(request.Identification.Trim(), null, cancellationToken);
        var client = new Client { IsActive = true };
        Apply(client, request);
        db.Clients.Add(client);
        await db.SaveChangesAsync(cancellationToken);
        audit.Created(nameof(Client), client.ClientId, request);
        return client;
    }

    private async Task EnsureUniqueIdentificationAsync(string identification, int? excludeId, CancellationToken cancellationToken)
    {
        var exists = await db.Clients.IgnoreQueryFilters()
            .AnyAsync(c => c.Identification == identification && (excludeId == null || c.ClientId != excludeId), cancellationToken);
        if (exists)
        {
            throw new ConflictException($"Ya existe un cliente registrado con la identificación {identification}.");
        }
    }

    private async Task<Client> FindAsync(int id, CancellationToken cancellationToken) =>
        await db.Clients.FirstOrDefaultAsync(c => c.ClientId == id, cancellationToken)
        ?? throw new NotFoundException("Cliente no encontrado.");

    private static void Apply(Client client, SaveClientRequest request)
    {
        client.Name = request.Name.Trim();
        client.Lastname = request.Lastname.Trim();
        client.Identification = request.Identification.Trim();
        client.Email = request.Email.Trim().ToLowerInvariant();
        client.PhoneNumber = request.PhoneNumber.Trim();
        client.Address = request.Address.Trim();
        client.ReferenceAddress = request.ReferenceAddress.Trim();
    }

    private static IQueryable<ClientDto> Project(IQueryable<Client> clients) => clients.Select(c => new ClientDto(
        c.ClientId,
        c.Name,
        c.Lastname,
        c.Identification,
        c.Email,
        c.PhoneNumber,
        c.Address,
        c.ReferenceAddress,
        c.IsActive,
        c.Contracts.Count(ct => ct.StatusId == ContractStatusCodes.Active || ct.StatusId == ContractStatusCodes.Renewed)));
}
