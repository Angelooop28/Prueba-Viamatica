using FluentValidation;
using Isp.Application.Common.Interfaces;
using Isp.Domain.Constants;
using Isp.Domain.Entities;
using Isp.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace Isp.Application.Features.Menus;

public sealed record MenuItemDto(int MenuId, string Title, string Icon, string Route, int OrderIndex);

public sealed record MenuDto(int MenuId, string Title, string Icon, string Route, int OrderIndex, IReadOnlyList<string> Roles);

public sealed record SaveMenuRequest(string Title, string Icon, string Route, int OrderIndex, IReadOnlyList<string> Roles);

public sealed class SaveMenuRequestValidator : AbstractValidator<SaveMenuRequest>
{
    private static readonly string[] ValidRoles = [RoleNames.Admin, RoleNames.Gestor, RoleNames.Cajero];

    public SaveMenuRequestValidator()
    {
        RuleFor(x => x.Title).NotEmpty().WithMessage("El título es obligatorio.")
            .MaximumLength(60).WithMessage("El título no puede superar 60 caracteres.");
        RuleFor(x => x.Icon).NotEmpty().WithMessage("El ícono es obligatorio.")
            .MaximumLength(40).WithMessage("El ícono no puede superar 40 caracteres.");
        RuleFor(x => x.Route).NotEmpty().WithMessage("La ruta es obligatoria.")
            .MaximumLength(100).WithMessage("La ruta no puede superar 100 caracteres.")
            .Must(r => r.StartsWith('/')).WithMessage("La ruta debe iniciar con '/'.");
        RuleFor(x => x.OrderIndex).GreaterThanOrEqualTo(0).WithMessage("El orden debe ser mayor o igual a 0.");
        RuleFor(x => x.Roles).NotEmpty().WithMessage("Debe asignar al menos un rol.");
        RuleForEach(x => x.Roles).Must(r => ValidRoles.Contains(r)).WithMessage("Rol no válido: {PropertyValue}.");
    }
}

public sealed class MenuService(IAppDbContext db, IAuditLogger audit, IValidator<SaveMenuRequest> validator)
{
    public async Task<IReadOnlyList<MenuItemDto>> GetMyMenuAsync(string roleName, CancellationToken cancellationToken) =>
        await db.RoleMenus.AsNoTracking()
            .Where(rm => rm.Role.RolName == roleName && !rm.Menu.IsDeleted)
            .OrderBy(rm => rm.Menu.OrderIndex)
            .Select(rm => new MenuItemDto(rm.Menu.MenuId, rm.Menu.Title, rm.Menu.Icon, rm.Menu.Route, rm.Menu.OrderIndex))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<MenuDto>> GetAllAsync(CancellationToken cancellationToken) =>
        await db.Menus.AsNoTracking()
            .OrderBy(m => m.OrderIndex)
            .Select(m => new MenuDto(m.MenuId, m.Title, m.Icon, m.Route, m.OrderIndex,
                m.RoleMenus.Select(rm => rm.Role.RolName).ToList()))
            .ToListAsync(cancellationToken);

    public async Task<MenuDto> GetByIdAsync(int id, CancellationToken cancellationToken) =>
        await db.Menus.AsNoTracking()
            .Where(m => m.MenuId == id)
            .Select(m => new MenuDto(m.MenuId, m.Title, m.Icon, m.Route, m.OrderIndex,
                m.RoleMenus.Select(rm => rm.Role.RolName).ToList()))
            .FirstOrDefaultAsync(cancellationToken)
        ?? throw new NotFoundException("Menú no encontrado.");

    public async Task<MenuDto> CreateAsync(SaveMenuRequest request, CancellationToken cancellationToken)
    {
        await validator.ValidateAndThrowAsync(request, cancellationToken);
        var menu = new Menu();
        await ApplyAsync(menu, request, cancellationToken);
        db.Menus.Add(menu);
        await db.SaveChangesAsync(cancellationToken);
        audit.Created(nameof(Menu), menu.MenuId, request);
        return await GetByIdAsync(menu.MenuId, cancellationToken);
    }

    public async Task<MenuDto> UpdateAsync(int id, SaveMenuRequest request, CancellationToken cancellationToken)
    {
        await validator.ValidateAndThrowAsync(request, cancellationToken);
        var menu = await db.Menus.Include(m => m.RoleMenus).FirstOrDefaultAsync(m => m.MenuId == id, cancellationToken)
            ?? throw new NotFoundException("Menú no encontrado.");
        await ApplyAsync(menu, request, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        audit.Updated(nameof(Menu), id, request);
        return await GetByIdAsync(id, cancellationToken);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken)
    {
        var menu = await db.Menus.FirstOrDefaultAsync(m => m.MenuId == id, cancellationToken)
            ?? throw new NotFoundException("Menú no encontrado.");
        menu.IsDeleted = true;
        await db.SaveChangesAsync(cancellationToken);
        audit.Deleted(nameof(Menu), id);
    }

    private async Task ApplyAsync(Menu menu, SaveMenuRequest request, CancellationToken cancellationToken)
    {
        menu.Title = request.Title.Trim();
        menu.Icon = request.Icon.Trim();
        menu.Route = request.Route.Trim();
        menu.OrderIndex = request.OrderIndex;

        var roleIds = await db.Roles.AsNoTracking()
            .Where(r => request.Roles.Contains(r.RolName))
            .Select(r => r.RolId)
            .ToListAsync(cancellationToken);

        foreach (var stale in menu.RoleMenus.Where(rm => !roleIds.Contains(rm.RolId)).ToList())
        {
            menu.RoleMenus.Remove(stale);
        }

        foreach (var roleId in roleIds.Where(id => menu.RoleMenus.All(rm => rm.RolId != id)))
        {
            menu.RoleMenus.Add(new RoleMenu { RolId = roleId });
        }
    }
}
