using FluentValidation;
using Isp.Application.Common.Interfaces;
using Isp.Domain.Constants;
using Isp.Domain.Entities;
using Isp.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace Isp.Application.Features.Auth;

public sealed class AuthService(
    IAppDbContext db,
    IPasswordHasher passwordHasher,
    IFieldEncryptor encryptor,
    ITokenService tokenService,
    ISecurityLogger securityLogger,
    IValidator<LoginRequest> loginValidator,
    IValidator<RecoverPasswordRequest> recoverValidator)
{
    public async Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        await loginValidator.ValidateAndThrowAsync(request, cancellationToken);

        var username = request.Username.Trim();
        var user = await db.Users
            .Include(u => u.Role)
            .FirstOrDefaultAsync(u => u.Username == username, cancellationToken);

        if (user is null)
        {
            securityLogger.LoginFailed(username, "Usuario inexistente");
            throw new UnauthorizedException("Usuario o contraseña incorrectos.");
        }

        EnsureCanLogin(user);

        if (!passwordHasher.Verify(request.Password, user.PasswordHash))
        {
            await RegisterFailedAttemptAsync(user, cancellationToken);
        }

        user.FailedAttempts = 0;
        user.IsSessionActive = true;
        await db.SaveChangesAsync(cancellationToken);

        securityLogger.LoginSucceeded(user.Username);

        var (token, expiresAt) = tokenService.CreateToken(user, user.Role.RolName);
        return new LoginResponse(token, expiresAt, ToProfile(user, user.Role.RolName));
    }

    public async Task LogoutAsync(int userId, CancellationToken cancellationToken)
    {
        var user = await db.Users.FirstOrDefaultAsync(u => u.UserId == userId, cancellationToken)
            ?? throw new NotFoundException("Usuario no encontrado.");

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        await db.Cashes
            .Where(c => c.ActiveUserId == userId)
            .ExecuteUpdateAsync(s => s.SetProperty(c => c.ActiveUserId, (int?)null), cancellationToken);

        user.IsSessionActive = false;
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        securityLogger.Logout(user.Username);
    }

    public async Task<UserProfileDto> GetProfileAsync(int userId, CancellationToken cancellationToken)
    {
        var user = await db.Users.AsNoTracking()
            .Include(u => u.Role)
            .FirstOrDefaultAsync(u => u.UserId == userId, cancellationToken)
            ?? throw new NotFoundException("Usuario no encontrado.");

        return ToProfile(user, user.Role.RolName);
    }

    public async Task RecoverPasswordAsync(RecoverPasswordRequest request, CancellationToken cancellationToken)
    {
        await recoverValidator.ValidateAndThrowAsync(request, cancellationToken);

        var identificationHash = encryptor.ComputeHash(request.Identification);
        var emailHash = encryptor.ComputeHash(request.Email);

        var user = await db.Users.FirstOrDefaultAsync(u =>
            u.Username == request.Username.Trim() &&
            u.IdentificationHash == identificationHash &&
            u.EmailHash == emailHash, cancellationToken);

        if (user is null)
        {
            securityLogger.LoginFailed(request.Username, "Recuperación de contraseña con datos no coincidentes");
            throw new BusinessRuleException("Los datos ingresados no coinciden con ningún usuario registrado.");
        }

        if (user.StatusId is UserStatusCodes.Pending or UserStatusCodes.Inactive)
        {
            throw new BusinessRuleException("El usuario no está habilitado para recuperar la contraseña.");
        }

        if (passwordHasher.Verify(request.NewPassword, user.PasswordHash))
        {
            throw new BusinessRuleException("La nueva contraseña debe ser diferente a la actual.");
        }

        // Verified identity (username + identification + email) is accepted as proof of ownership,
        // so a successful recovery also lifts the lock produced by failed login attempts.
        user.PasswordHash = passwordHasher.Hash(request.NewPassword);
        user.FailedAttempts = 0;
        if (user.StatusId == UserStatusCodes.Blocked)
        {
            user.StatusId = UserStatusCodes.Active;
        }

        await db.SaveChangesAsync(cancellationToken);
        securityLogger.PasswordRecovered(user.Username);
    }

    private void EnsureCanLogin(User user)
    {
        var reason = user.StatusId switch
        {
            UserStatusCodes.Blocked => "Su usuario está bloqueado por superar los intentos fallidos. Recupere su contraseña o contacte al administrador.",
            UserStatusCodes.Pending => "Su usuario está pendiente de aprobación por el administrador.",
            UserStatusCodes.Inactive => "Su usuario se encuentra inactivo.",
            _ => null
        };

        if (reason is null)
        {
            return;
        }

        securityLogger.LoginFailed(user.Username, $"Estado {user.StatusId}");
        throw new ForbiddenException(reason);
    }

    private async Task RegisterFailedAttemptAsync(User user, CancellationToken cancellationToken)
    {
        user.FailedAttempts++;
        var blocked = user.FailedAttempts >= BusinessLimits.MaxFailedLoginAttempts;
        if (blocked)
        {
            user.StatusId = UserStatusCodes.Blocked;
            user.IsSessionActive = false;
        }

        await db.SaveChangesAsync(cancellationToken);
        securityLogger.LoginFailed(user.Username, blocked ? "Contraseña incorrecta, usuario bloqueado" : "Contraseña incorrecta");

        if (blocked)
        {
            throw new ForbiddenException("Usuario bloqueado por superar 3 intentos fallidos. Recupere su contraseña o contacte al administrador.");
        }

        var remaining = BusinessLimits.MaxFailedLoginAttempts - user.FailedAttempts;
        throw new UnauthorizedException($"Usuario o contraseña incorrectos. Intentos restantes: {remaining}.");
    }

    private UserProfileDto ToProfile(User user, string roleName) => new(
        user.UserId,
        user.Username,
        encryptor.Decrypt(user.EmailEncrypted),
        encryptor.Decrypt(user.IdentificationEncrypted),
        roleName,
        user.StatusId);
}
