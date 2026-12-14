using Ecommerce.WebApi.Data;
using Ecommerce.WebApi.Dtos;
using Ecommerce.WebApi.Entities;
using Ecommerce.WebApi.Extensions;
using Ecommerce.WebApi.Middleware;
using Microsoft.EntityFrameworkCore;

namespace Ecommerce.WebApi.Business
{
    /// <summary>Gestión de roles para el administrador (HU-19).</summary>
    public class RoleBusiness(AppDbContext _db)
    {
        private static readonly string[] SystemRoles =
            [ClaimsPrincipalExtensions.AdminRole, ClaimsPrincipalExtensions.ClientRole];

        public async Task<IEnumerable<RoleResponse>> GetAll()
        {
            var roles = await _db.Roles
                .AsNoTracking()
                .OrderBy(r => r.RoleId)
                .Select(r => new { r.RoleId, r.Name, r.Description, UserCount = r.Users.Count })
                .ToListAsync();

            return roles.Select(r => new RoleResponse(
                r.RoleId, r.Name, r.Description, r.UserCount, SystemRoles.Contains(r.Name)));
        }

        public async Task<int> Create(CreateRoleRequest req)
        {
            var name = (req.name ?? "").Trim();
            var description = string.IsNullOrWhiteSpace(req.description) ? null : req.description.Trim();

            if (name.Length < 2 || name.Length > 50)
                throw new BusinessException("El nombre del rol debe tener entre 2 y 50 caracteres.");
            if (description is not null && description.Length > 200)
                throw new BusinessException("La descripción no puede superar 200 caracteres.");
            if (await _db.Roles.AnyAsync(r => r.Name == name))
                throw new BusinessException("Ya existe un rol con ese nombre.", StatusCodes.Status409Conflict);

            var role = new Role { Name = name, Description = description };
            _db.Roles.Add(role);
            await _db.SaveChangesAsync();
            return role.RoleId;
        }

        public async Task Delete(int roleId)
        {
            var role = await _db.Roles.FirstOrDefaultAsync(r => r.RoleId == roleId)
                ?? throw new BusinessException("El rol no existe.", StatusCodes.Status404NotFound);

            if (SystemRoles.Contains(role.Name))
                throw new BusinessException("Los roles Admin y Cliente no se pueden eliminar.");
            if (await _db.Users.AnyAsync(u => u.RoleId == roleId))
                throw new BusinessException("Hay usuarios con este rol. Cámbiales el rol antes de eliminarlo.", StatusCodes.Status409Conflict);

            _db.Roles.Remove(role);
            await _db.SaveChangesAsync();
        }
    }
}
