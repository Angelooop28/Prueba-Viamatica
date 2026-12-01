using FluentValidation;
using Isp.Application.Common.Interfaces;
using Isp.Application.Common.Models;
using Isp.Application.Common.Validation;
using Isp.Domain.Constants;
using Isp.Domain.Entities;
using Isp.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace Isp.Application.Features.Users;

public sealed class UserService(
    IAppDbContext db,
    ICurrentUserService currentUser,
    IFieldEncryptor encryptor,
    IPasswordHasher passwordHasher,
    ISpreadsheetService spreadsheet,
    IAuditLogger audit,
    IValidator<CreateUserRequest> createValidator,
    IValidator<UpdateUserRequest> updateValidator,
    IValidator<ChangeUserStatusRequest> statusValidator)
{
    private static readonly string[] BulkHeaders = ["username", "email", "identification", "password", "role"];

    private sealed record UserRow(
        int UserId, string Username, string EmailEncrypted, string IdentificationEncrypted, string Role,
        string StatusId, string StatusDescription, int FailedAttempts, bool IsSessionActive, DateTime CreationDate,
        string? CreatedBy, string? ApprovedBy, DateTime? DateApproval, List<string> Cashes);

    public async Task<PagedResult<UserDto>> GetPagedAsync(UserQuery query, CancellationToken cancellationToken)
    {
        var users = db.Users.AsNoTracking().Where(u => u.Role.RolName != RoleNames.Admin);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            var lowered = term.ToLower();
            var hash = encryptor.ComputeHash(term);
            users = users.Where(u =>
                u.Username.ToLower().Contains(lowered) ||
                u.EmailHash == hash ||
                u.IdentificationHash == hash);
        }

        if (!string.IsNullOrWhiteSpace(query.Role))
        {
            users = users.Where(u => u.Role.RolName == query.Role);
        }

        if (!string.IsNullOrWhiteSpace(query.StatusId))
        {
            users = users.Where(u => u.StatusId == query.StatusId);
        }

        var page = await Project(users.OrderByDescending(u => u.CreationDate)).ToPagedResultAsync(query, cancellationToken);
        return new PagedResult<UserDto>(page.Items.Select(ToDto).ToList(), page.TotalCount, page.Page, page.PageSize);
    }

    public async Task<UserDto> GetByIdAsync(int id, CancellationToken cancellationToken)
    {
        var row = await Project(db.Users.AsNoTracking().Where(u => u.UserId == id)).FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException("Usuario no encontrado.");
        return ToDto(row);
    }

    public async Task<IReadOnlyList<UserDto>> GetPendingCreatedByMeAsync(CancellationToken cancellationToken)
    {
        var rows = await Project(db.Users.AsNoTracking()
                .Where(u => u.UserCreate == currentUser.UserId && u.StatusId == UserStatusCodes.Pending)
                .OrderByDescending(u => u.CreationDate))
            .ToListAsync(cancellationToken);
        return rows.Select(ToDto).ToList();
    }

    public async Task<IReadOnlyList<UserDto>> GetActiveCashiersAsync(CancellationToken cancellationToken)
    {
        var rows = await Project(db.Users.AsNoTracking()
                .Where(u => u.Role.RolName == RoleNames.Cajero && u.StatusId == UserStatusCodes.Active)
                .OrderBy(u => u.Username))
            .ToListAsync(cancellationToken);
        return rows.Select(ToDto).ToList();
    }

    public async Task<UserDto> CreateAsync(CreateUserRequest request, CancellationToken cancellationToken)
    {
        await createValidator.ValidateAndThrowAsync(request, cancellationToken);
        var user = await BuildUserAsync(request, cancellationToken);

        db.Users.Add(user);
        await db.SaveChangesAsync(cancellationToken);
        audit.Created(nameof(User), user.UserId, new { user.Username, request.Role, user.StatusId });

        return await GetByIdAsync(user.UserId, cancellationToken);
    }

    public async Task<UserDto> UpdateAsync(int id, UpdateUserRequest request, CancellationToken cancellationToken)
    {
        await updateValidator.ValidateAndThrowAsync(request, cancellationToken);
        var user = await FindManageableUserAsync(id, cancellationToken);

        var emailHash = encryptor.ComputeHash(request.Email);
        var identificationHash = encryptor.ComputeHash(request.Identification);
        await EnsureUniqueAsync(null, emailHash, identificationHash, id, cancellationToken);

        user.EmailEncrypted = encryptor.Encrypt(request.Email.Trim());
        user.EmailHash = emailHash;
        user.IdentificationEncrypted = encryptor.Encrypt(request.Identification.Trim());
        user.IdentificationHash = identificationHash;
        user.RolId = await GetRoleIdAsync(request.Role, cancellationToken);
        if (!string.IsNullOrEmpty(request.Password))
        {
            user.PasswordHash = passwordHasher.Hash(request.Password);
        }

        await db.SaveChangesAsync(cancellationToken);
        audit.Updated(nameof(User), id, new { user.Username, request.Role });
        return await GetByIdAsync(id, cancellationToken);
    }

    public async Task<UserDto> ChangeStatusAsync(int id, ChangeUserStatusRequest request, CancellationToken cancellationToken)
    {
        await statusValidator.ValidateAndThrowAsync(request, cancellationToken);
        var user = await FindManageableUserAsync(id, cancellationToken);

        if (user.StatusId == UserStatusCodes.Pending)
        {
            throw new BusinessRuleException("El usuario está pendiente; utilice la opción de aprobación.");
        }

        user.StatusId = request.StatusId;
        if (request.StatusId == UserStatusCodes.Active)
        {
            user.FailedAttempts = 0;
        }
        else
        {
            user.IsSessionActive = false;
            await ReleaseCashesAsync(id, cancellationToken);
        }

        await db.SaveChangesAsync(cancellationToken);
        audit.Updated(nameof(User), id, new { Status = request.StatusId });
        return await GetByIdAsync(id, cancellationToken);
    }

    public async Task<UserDto> ApproveAsync(int id, CancellationToken cancellationToken)
    {
        var user = await FindManageableUserAsync(id, cancellationToken);
        if (user.StatusId != UserStatusCodes.Pending)
        {
            throw new BusinessRuleException("Solo se pueden aprobar usuarios en estado pendiente.");
        }

        user.StatusId = UserStatusCodes.Active;
        user.UserApproval = currentUser.UserId;
        user.DateApproval = DateTime.UtcNow;

        await db.SaveChangesAsync(cancellationToken);
        audit.Updated(nameof(User), id, new { Status = UserStatusCodes.Active, ApprovedBy = currentUser.Username });
        return await GetByIdAsync(id, cancellationToken);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken)
    {
        var user = await FindManageableUserAsync(id, cancellationToken);
        if (user.UserId == currentUser.UserId)
        {
            throw new BusinessRuleException("No puede eliminar su propio usuario.");
        }

        await ReleaseCashesAsync(id, cancellationToken);
        await db.UserCashes.Where(uc => uc.UserId == id).ExecuteDeleteAsync(cancellationToken);

        user.IsDeleted = true;
        user.IsSessionActive = false;
        await db.SaveChangesAsync(cancellationToken);
        audit.Deleted(nameof(User), id);
    }

    public async Task<BulkImportResult> BulkImportAsync(Stream stream, string fileName, CancellationToken cancellationToken)
    {
        var rows = spreadsheet.Read(stream, fileName);
        var errors = new List<BulkImportError>();
        var imported = 0;
        var seenUsernames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var row in rows)
        {
            var rawId = row.Get("identification", "identificacion", "cedula", "ruc");
            if (rawId.Length == 9 && rawId.All(char.IsDigit))
            {
                rawId = "0" + rawId;
            }

            var request = new CreateUserRequest(
                row.Get("username", "user_name", "user", "usuario"),
                row.Get("email", "correo", "mail"),
                rawId,
                row.Get("password", "clave", "contrasena"),
                row.Get("role", "rol").ToUpperInvariant());

            var messages = (await createValidator.CollectErrorsAsync(request, cancellationToken)).ToList();
            if (messages.Count == 0 && !seenUsernames.Add(request.Username))
            {
                messages.Add("El nombre de usuario está repetido dentro del archivo.");
            }

            if (messages.Count > 0)
            {
                errors.Add(new BulkImportError(row.RowNumber, messages));
                continue;
            }

            try
            {
                var user = await BuildUserAsync(request, cancellationToken);
                db.Users.Add(user);
                await db.SaveChangesAsync(cancellationToken);
                audit.Created(nameof(User), user.UserId, new { user.Username, request.Role, user.StatusId, Source = "BulkImport" });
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
            ["cajero003", "cajero003@isp.com", "0912345678", "Cajero2026", RoleNames.Cajero],
            ["gestor003", "gestor003@isp.com", "0923456789", "Gestor2026", RoleNames.Gestor]
        ]);
        return new FileResultDto(content, "plantilla_usuarios.xlsx", SpreadsheetTemplates.XlsxContentType);
    }

    private async Task<User> BuildUserAsync(CreateUserRequest request, CancellationToken cancellationToken)
    {
        var username = request.Username.Trim();
        var emailHash = encryptor.ComputeHash(request.Email);
        var identificationHash = encryptor.ComputeHash(request.Identification);
        await EnsureUniqueAsync(username, emailHash, identificationHash, null, cancellationToken);

        // Users created by a GESTOR require ADMIN approval before they can log in.
        var status = currentUser.IsInRole(RoleNames.Admin) ? UserStatusCodes.Active : UserStatusCodes.Pending;

        return new User
        {
            Username = username,
            EmailEncrypted = encryptor.Encrypt(request.Email.Trim()),
            EmailHash = emailHash,
            IdentificationEncrypted = encryptor.Encrypt(request.Identification.Trim()),
            IdentificationHash = identificationHash,
            PasswordHash = passwordHasher.Hash(request.Password),
            RolId = await GetRoleIdAsync(request.Role, cancellationToken),
            StatusId = status,
            CreationDate = DateTime.UtcNow,
            UserCreate = currentUser.UserId,
            UserApproval = status == UserStatusCodes.Active ? currentUser.UserId : null,
            DateApproval = status == UserStatusCodes.Active ? DateTime.UtcNow : null
        };
    }

    private async Task EnsureUniqueAsync(string? username, string emailHash, string identificationHash, int? excludeId, CancellationToken cancellationToken)
    {
        var others = db.Users.IgnoreQueryFilters().AsNoTracking().Where(u => excludeId == null || u.UserId != excludeId);

        if (username is not null && await others.AnyAsync(u => u.Username == username, cancellationToken))
        {
            throw new ConflictException($"El nombre de usuario '{username}' ya está registrado.");
        }

        if (await others.AnyAsync(u => u.EmailHash == emailHash, cancellationToken))
        {
            throw new ConflictException("El correo electrónico ya está registrado.");
        }

        if (await others.AnyAsync(u => u.IdentificationHash == identificationHash, cancellationToken))
        {
            throw new ConflictException("La identificación ya está registrada.");
        }
    }

    private async Task<int> GetRoleIdAsync(string roleName, CancellationToken cancellationToken) =>
        await db.Roles.AsNoTracking()
            .Where(r => r.RolName == roleName)
            .Select(r => (int?)r.RolId)
            .FirstOrDefaultAsync(cancellationToken)
        ?? throw new BusinessRuleException($"El rol '{roleName}' no existe.");

    private async Task<User> FindManageableUserAsync(int id, CancellationToken cancellationToken)
    {
        var user = await db.Users.Include(u => u.Role).FirstOrDefaultAsync(u => u.UserId == id, cancellationToken)
            ?? throw new NotFoundException("Usuario no encontrado.");

        if (user.Role.RolName == RoleNames.Admin)
        {
            throw new ForbiddenException("No se permite modificar usuarios administradores.");
        }

        return user;
    }

    private Task<int> ReleaseCashesAsync(int userId, CancellationToken cancellationToken) =>
        db.Cashes.Where(c => c.ActiveUserId == userId)
            .ExecuteUpdateAsync(s => s.SetProperty(c => c.ActiveUserId, (int?)null), cancellationToken);

    private IQueryable<UserRow> Project(IQueryable<User> users) => users.Select(u => new UserRow(
        u.UserId,
        u.Username,
        u.EmailEncrypted,
        u.IdentificationEncrypted,
        u.Role.RolName,
        u.StatusId,
        u.Status.Description,
        u.FailedAttempts,
        u.IsSessionActive,
        u.CreationDate,
        db.Users.IgnoreQueryFilters().Where(c => c.UserId == u.UserCreate).Select(c => c.Username).FirstOrDefault(),
        db.Users.IgnoreQueryFilters().Where(a => a.UserId == u.UserApproval).Select(a => a.Username).FirstOrDefault(),
        u.DateApproval,
        u.UserCashes.Select(uc => uc.Cash.CashDescription).ToList()));

    private UserDto ToDto(UserRow row) => new(
        row.UserId,
        row.Username,
        encryptor.Decrypt(row.EmailEncrypted),
        encryptor.Decrypt(row.IdentificationEncrypted),
        row.Role,
        row.StatusId,
        row.StatusDescription,
        row.FailedAttempts,
        row.IsSessionActive,
        row.CreationDate,
        row.CreatedBy,
        row.ApprovedBy,
        row.DateApproval,
        row.Cashes);
}
