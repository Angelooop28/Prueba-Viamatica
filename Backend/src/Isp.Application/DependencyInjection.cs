using FluentValidation;
using Isp.Application.Features.Attentions;
using Isp.Application.Features.Auth;
using Isp.Application.Features.Cashes;
using Isp.Application.Features.Catalogs;
using Isp.Application.Features.Clients;
using Isp.Application.Features.Contracts;
using Isp.Application.Features.Menus;
using Isp.Application.Features.Payments;
using Isp.Application.Features.Reporting;
using Isp.Application.Features.Turns;
using Isp.Application.Features.Users;
using Microsoft.Extensions.DependencyInjection;

namespace Isp.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);

        services.AddScoped<AuthService>();
        services.AddScoped<UserService>();
        services.AddScoped<MenuService>();
        services.AddScoped<CashService>();
        services.AddScoped<ClientService>();
        services.AddScoped<CatalogService>();
        services.AddScoped<TurnService>();
        services.AddScoped<AttentionService>();
        services.AddScoped<ContractService>();
        services.AddScoped<PaymentService>();
        services.AddScoped<ReportingService>();

        return services;
    }
}
