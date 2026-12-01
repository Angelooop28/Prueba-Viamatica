using Isp.Application.Common.Interfaces;
using Isp.Domain.Constants;
using Isp.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Isp.Infrastructure.Persistence;

public sealed class DatabaseInitializer(
    AppDbContext db,
    IPasswordHasher passwordHasher,
    IFieldEncryptor encryptor,
    ILogger<DatabaseInitializer> logger)
{
    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        const int maxAttempts = 10;
        for (var attempt = 1; attempt <= maxAttempts; attempt++)
        {
            try
            {
                await db.Database.MigrateAsync(cancellationToken);
                break;
            }
            catch (Exception ex) when (attempt < maxAttempts && !cancellationToken.IsCancellationRequested)
            {
                logger.LogWarning(ex, "Database connection attempt {Attempt}/{Max} failed; retrying in 2s.", attempt, maxAttempts);
                await Task.Delay(TimeSpan.FromSeconds(2), cancellationToken);
            }
        }

        await ApplyStoredProceduresAsync(cancellationToken);
        await SeedAsync(cancellationToken);
    }

    private async Task ApplyStoredProceduresAsync(CancellationToken cancellationToken)
    {
        var candidates = new[]
        {
            Path.Combine(AppContext.BaseDirectory, "Sql", "02_stored_procedures.sql"),
            Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "Database", "02_stored_procedures.sql"))
        };

        var sqlPath = candidates.FirstOrDefault(File.Exists);
        if (sqlPath is null)
        {
            logger.LogWarning("Stored procedures script 02_stored_procedures.sql not found in expected locations.");
            return;
        }

        var sql = await File.ReadAllTextAsync(sqlPath, cancellationToken);
        var connection = db.Database.GetDbConnection();
        var shouldClose = connection.State != System.Data.ConnectionState.Open;
        if (shouldClose)
        {
            await connection.OpenAsync(cancellationToken);
        }

        try
        {
            await using var command = connection.CreateCommand();
            command.CommandText = sql;
            await command.ExecuteNonQueryAsync(cancellationToken);
        }
        finally
        {
            if (shouldClose)
            {
                await connection.CloseAsync();
            }
        }
    }

    private async Task SeedAsync(CancellationToken cancellationToken)
    {
        if (!await db.Roles.AnyAsync(cancellationToken))
        {
            db.Roles.AddRange(
                new Role { RolId = 1, RolName = RoleNames.Admin },
                new Role { RolId = 2, RolName = RoleNames.Gestor },
                new Role { RolId = 3, RolName = RoleNames.Cajero });
            await db.SaveChangesAsync(cancellationToken);
        }

        if (!await db.UserStatuses.AnyAsync(cancellationToken))
        {
            db.UserStatuses.AddRange(
                new UserStatus { StatusId = UserStatusCodes.Active, Description = "Activo" },
                new UserStatus { StatusId = UserStatusCodes.Inactive, Description = "Inactivo" },
                new UserStatus { StatusId = UserStatusCodes.Pending, Description = "Pendiente de aprobación" },
                new UserStatus { StatusId = UserStatusCodes.Blocked, Description = "Bloqueado" });
            await db.SaveChangesAsync(cancellationToken);
        }

        if (!await db.ContractStatuses.AnyAsync(cancellationToken))
        {
            db.ContractStatuses.AddRange(
                new ContractStatus { StatusId = ContractStatusCodes.Active, Description = "Vigente" },
                new ContractStatus { StatusId = ContractStatusCodes.Substituted, Description = "Sustituido" },
                new ContractStatus { StatusId = ContractStatusCodes.Renewed, Description = "Renovación" },
                new ContractStatus { StatusId = ContractStatusCodes.Cancelled, Description = "Cancelado" });
            await db.SaveChangesAsync(cancellationToken);
        }

        if (!await db.AttentionStatuses.AnyAsync(cancellationToken))
        {
            db.AttentionStatuses.AddRange(
                new AttentionStatus { StatusId = AttentionStatusCodes.Pending, Description = "PENDIENTE" },
                new AttentionStatus { StatusId = AttentionStatusCodes.InProgress, Description = "EN_ATENCION" },
                new AttentionStatus { StatusId = AttentionStatusCodes.Attended, Description = "ATENDIDO" },
                new AttentionStatus { StatusId = AttentionStatusCodes.Cancelled, Description = "CANCELADO" });
            await db.SaveChangesAsync(cancellationToken);
        }

        if (!await db.AttentionTypes.IgnoreQueryFilters().AnyAsync(cancellationToken))
        {
            db.AttentionTypes.AddRange(
                new AttentionType { AttentionTypeId = "AC", Description = "Atención al Cliente / Contratación" },
                new AttentionType { AttentionTypeId = "PS", Description = "Pago de Servicio" },
                new AttentionType { AttentionTypeId = "CS", Description = "Cambio de Servicio / Forma de Pago" },
                new AttentionType { AttentionTypeId = "CC", Description = "Cancelación de Contrato" });
            await db.SaveChangesAsync(cancellationToken);
        }

        if (!await db.PaymentMethods.IgnoreQueryFilters().AnyAsync(cancellationToken))
        {
            db.PaymentMethods.AddRange(
                new PaymentMethod { Description = "Efectivo" },
                new PaymentMethod { Description = "Transferencia Bancaria" },
                new PaymentMethod { Description = "Tarjeta de Crédito / Débito" });
            await db.SaveChangesAsync(cancellationToken);
        }

        if (!await db.Services.IgnoreQueryFilters().AnyAsync(cancellationToken))
        {
            db.Services.AddRange(
                new Service
                {
                    ServiceName = "Fibra Hogar 100 Mbps",
                    ServiceDescription = "Internet simétrico por fibra óptica ideal para hogar y estudio.",
                    SpeedMbps = 100,
                    Price = 22.99m,
                    Devices = [new Device { DeviceName = "ONT Dual Band Wi-Fi 5" }]
                },
                new Service
                {
                    ServiceName = "Fibra Plus 300 Mbps",
                    ServiceDescription = "Alta velocidad simétrica para teletrabajo, streaming 4K y gaming.",
                    SpeedMbps = 300,
                    Price = 32.99m,
                    Devices =
                    [
                        new Device { DeviceName = "ONT Wi-Fi 6 AX3000" },
                        new Device { DeviceName = "Nodo Mesh Auxiliar" }
                    ]
                },
                new Service
                {
                    ServiceName = "Fibra Pro 600 Mbps",
                    ServiceDescription = "Plan corporativo y residencial premium de ultra baja latencia.",
                    SpeedMbps = 600,
                    Price = 49.99m,
                    Devices =
                    [
                        new Device { DeviceName = "ONT Wi-Fi 6E Tri-Band" },
                        new Device { DeviceName = "Pack 2 Nodos Mesh Gigabit" }
                    ]
                });
            await db.SaveChangesAsync(cancellationToken);
        }

        if (!await db.Cashes.IgnoreQueryFilters().AnyAsync(cancellationToken))
        {
            db.Cashes.AddRange(
                new Cash { CashDescription = "Caja Principal 01", Active = true },
                new Cash { CashDescription = "Caja Atención 02", Active = true });
            await db.SaveChangesAsync(cancellationToken);
        }

        if (!await db.Users.IgnoreQueryFilters().AnyAsync(cancellationToken))
        {
            var roles = await db.Roles.ToDictionaryAsync(r => r.RolName, r => r.RolId, cancellationToken);
            var now = DateTime.UtcNow;

            User BuildSeedUser(string username, string email, string identification, string password, int rolId, int? createdBy = null) => new()
            {
                Username = username,
                EmailEncrypted = encryptor.Encrypt(email),
                EmailHash = encryptor.ComputeHash(email),
                IdentificationEncrypted = encryptor.Encrypt(identification),
                IdentificationHash = encryptor.ComputeHash(identification),
                PasswordHash = passwordHasher.Hash(password),
                RolId = rolId,
                StatusId = UserStatusCodes.Active,
                CreationDate = now,
                UserCreate = createdBy,
                UserApproval = createdBy,
                DateApproval = now
            };

            var admin = BuildSeedUser("admin2026", "admin@viamatica-isp.com", "0900000001", "Admin2026", roles[RoleNames.Admin]);
            db.Users.Add(admin);
            await db.SaveChangesAsync(cancellationToken);

            var gestor = BuildSeedUser("gestor2026", "gestor@viamatica-isp.com", "0900000002", "Gestor2026", roles[RoleNames.Gestor], admin.UserId);
            var cajero1 = BuildSeedUser("cajero001", "cajero001@viamatica-isp.com", "0900000003", "Cajero2026", roles[RoleNames.Cajero], admin.UserId);
            var cajero2 = BuildSeedUser("cajero002", "cajero002@viamatica-isp.com", "0900000004", "Cajero2026", roles[RoleNames.Cajero], admin.UserId);

            db.Users.AddRange(gestor, cajero1, cajero2);
            await db.SaveChangesAsync(cancellationToken);

            var cashes = await db.Cashes.OrderBy(c => c.CashId).ToListAsync(cancellationToken);
            if (cashes.Count >= 2)
            {
                db.UserCashes.AddRange(
                    new UserCash { CashId = cashes[0].CashId, UserId = cajero1.UserId },
                    new UserCash { CashId = cashes[0].CashId, UserId = cajero2.UserId },
                    new UserCash { CashId = cashes[1].CashId, UserId = cajero2.UserId });
                await db.SaveChangesAsync(cancellationToken);
            }
        }

        if (!await db.Menus.IgnoreQueryFilters().AnyAsync(cancellationToken))
        {
            var roles = await db.Roles.ToDictionaryAsync(r => r.RolName, r => r.RolId, cancellationToken);

            var mWelcome = new Menu { Title = "Bienvenida", Icon = "home", Route = "/welcome", OrderIndex = 1 };
            var mDashboard = new Menu { Title = "Dashboard Analítico", Icon = "chart", Route = "/dashboard", OrderIndex = 2 };
            var mUsers = new Menu { Title = "Usuarios", Icon = "users", Route = "/admin/users", OrderIndex = 3 };
            var mTurns = new Menu { Title = "Turnos y Cajas", Icon = "ticket", Route = "/gestor/turns", OrderIndex = 4 };
            var mCashOps = new Menu { Title = "Procesos de Caja", Icon = "cash", Route = "/cashier/operations", OrderIndex = 5 };
            var mClients = new Menu { Title = "Clientes", Icon = "id-card", Route = "/cashier/clients", OrderIndex = 6 };

            db.Menus.AddRange(mWelcome, mDashboard, mUsers, mTurns, mCashOps, mClients);
            await db.SaveChangesAsync(cancellationToken);

            db.RoleMenus.AddRange(
                new RoleMenu { RolId = roles[RoleNames.Admin], MenuId = mWelcome.MenuId },
                new RoleMenu { RolId = roles[RoleNames.Admin], MenuId = mDashboard.MenuId },
                new RoleMenu { RolId = roles[RoleNames.Admin], MenuId = mUsers.MenuId },
                new RoleMenu { RolId = roles[RoleNames.Gestor], MenuId = mWelcome.MenuId },
                new RoleMenu { RolId = roles[RoleNames.Gestor], MenuId = mTurns.MenuId },
                new RoleMenu { RolId = roles[RoleNames.Cajero], MenuId = mWelcome.MenuId },
                new RoleMenu { RolId = roles[RoleNames.Cajero], MenuId = mCashOps.MenuId },
                new RoleMenu { RolId = roles[RoleNames.Cajero], MenuId = mClients.MenuId });
            await db.SaveChangesAsync(cancellationToken);
        }

        if (!await db.Clients.IgnoreQueryFilters().AnyAsync(cancellationToken))
        {
            var client = new Client
            {
                Name = "Andrea",
                Lastname = "Zambrano",
                Identification = "0918273645",
                Email = "andrea.zambrano@cliente.ec",
                PhoneNumber = "0998765432",
                Address = "Av. Francisco de Orellana, Edificio World Trade Center",
                ReferenceAddress = "Torre A junto a la recepción principal",
                IsActive = true
            };
            db.Clients.Add(client);
            await db.SaveChangesAsync(cancellationToken);

            var service = await db.Services.OrderBy(s => s.ServiceId).FirstAsync(cancellationToken);
            var method = await db.PaymentMethods.OrderBy(m => m.MethodPaymentId).FirstAsync(cancellationToken);
            var now = DateTime.UtcNow;

            var contract = new Contract
            {
                ClientId = client.ClientId,
                ServiceId = service.ServiceId,
                MethodPaymentId = method.MethodPaymentId,
                StatusId = ContractStatusCodes.Active,
                StartDate = now.AddMonths(-1),
                EndDate = now.AddMonths(11)
            };
            db.Contracts.Add(contract);
            await db.SaveChangesAsync(cancellationToken);

            db.Payments.Add(new Payment
            {
                ClientId = client.ClientId,
                ContractId = contract.ContractId,
                Amount = service.Price,
                PaymentDate = now.AddDays(-5)
            });
            await db.SaveChangesAsync(cancellationToken);
        }
    }
}
