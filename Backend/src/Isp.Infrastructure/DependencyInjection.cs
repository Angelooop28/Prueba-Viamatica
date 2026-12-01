using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Isp.Application.Common.Interfaces;
using Isp.Domain.Constants;
using Isp.Domain.Interfaces;
using Isp.Infrastructure.Logging;
using Isp.Infrastructure.Persistence;
using Isp.Infrastructure.Persistence.Repositories;
using Isp.Infrastructure.Security;
using Isp.Infrastructure.Spreadsheets;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace Isp.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<SecuritySettings>(configuration.GetSection(SecuritySettings.SectionName));
        var security = configuration.GetSection(SecuritySettings.SectionName).Get<SecuritySettings>() ?? new SecuritySettings();

        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("DefaultConnection must be configured.");

        services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql(connectionString, npgsql =>
                   {
                       npgsql.MigrationsAssembly(typeof(AppDbContext).Assembly.FullName);
                       npgsql.CommandTimeout(30);
                   })
                   .UseSnakeCaseNamingConvention());

        services.AddScoped<IAppDbContext>(sp => sp.GetRequiredService<AppDbContext>());
        services.AddScoped<ITurnRepository, DapperTurnRepository>();
        services.AddScoped<IReportingRepository, DapperReportingRepository>();
        services.AddScoped<DatabaseInitializer>();

        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUserService, CurrentUserService>();
        services.AddSingleton<IPasswordHasher, BcryptPasswordHasher>();
        services.AddSingleton<IFieldEncryptor, AesFieldEncryptor>();
        services.AddSingleton<ITokenService, JweTokenService>();
        services.AddSingleton<IBusinessClock, BusinessClock>();
        services.AddScoped<IAuditLogger, SerilogAuditLogger>();
        services.AddSingleton<ISecurityLogger, SerilogSecurityLogger>();
        services.AddSingleton<ISpreadsheetService, SpreadsheetService>();

        var signingKey = new SymmetricSecurityKey(AesFieldEncryptor.DeriveKey256(security.SigningKey));
        var encryptionKey = new SymmetricSecurityKey(AesFieldEncryptor.DeriveKey512(security.EncryptionKey));

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = security.Issuer,
                    ValidateAudience = true,
                    ValidAudience = security.Audience,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = signingKey,
                    TokenDecryptionKey = encryptionKey,
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromMinutes(1),
                    NameClaimType = ClaimTypes.Name,
                    RoleClaimType = ClaimTypes.Role
                };

                options.Events = new JwtBearerEvents
                {
                    OnTokenValidated = async ctx =>
                    {
                        var rawId = ctx.Principal?.FindFirstValue(ClaimTypes.NameIdentifier)
                            ?? ctx.Principal?.FindFirstValue(JwtRegisteredClaimNames.Sub);
                        if (!int.TryParse(rawId, out var userId))
                        {
                            ctx.Fail("Token inválido.");
                            return;
                        }

                        var db = ctx.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
                        var state = await db.Users.AsNoTracking()
                            .Where(u => u.UserId == userId)
                            .Select(u => new { u.StatusId, u.IsSessionActive })
                            .FirstOrDefaultAsync(ctx.HttpContext.RequestAborted);

                        if (state is null || state.StatusId != UserStatusCodes.Active || !state.IsSessionActive)
                        {
                            ctx.Fail("La sesión ya no se encuentra activa.");
                        }
                    }
                };
            });

        services.AddAuthorization();
        return services;
    }
}
