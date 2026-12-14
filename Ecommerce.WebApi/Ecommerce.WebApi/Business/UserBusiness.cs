using Ecommerce.WebApi.Data;
using Ecommerce.WebApi.Dtos;
using Ecommerce.WebApi.Entities;
using Ecommerce.WebApi.Extensions;
using Ecommerce.WebApi.Middleware;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Ecommerce.WebApi.Business
{
    /// <summary>Gestión de usuarios para el administrador (HU-19).</summary>
    public class UserBusiness(AppDbContext _db)
    {
        private readonly PasswordHasher<User> _hasher = new();

        public async Task<IEnumerable<UserResponse>> GetAll()
        {
            var users = await _db.Users
                .AsNoTracking()
                .OrderBy(u => u.UserId)
                .Select(u => new { u.UserId, u.FullName, u.Email, u.RoleId, RoleName = u.Role.Name, u.IsActive, u.CreatedAt })
                .ToListAsync();

            return users.Select(u => new UserResponse(
                u.UserId, u.FullName, u.Email, u.RoleId, u.RoleName, u.IsActive,
                u.CreatedAt.ToString("dd-MM-yyyy HH:mm")));
        }

        public async Task<int> Create(CreateUserRequest req)
        {
            var fullName = (req.fullName ?? "").Trim();
            var email = AuthBusiness.NormalizeEmail(req.email);

            ValidateName(fullName);
            if (!AuthBusiness.IsValidEmail(email))
                throw new BusinessException("El correo electrónico no es válido.");
            AuthBusiness.ValidatePassword(req.password ?? "");

            if (await _db.Users.AnyAsync(u => u.Email == email))
                throw new BusinessException("Ya existe una cuenta con ese correo.", StatusCodes.Status409Conflict);

            var role = await _db.Roles.FirstOrDefaultAsync(r => r.RoleId == req.roleId)
                ?? throw new BusinessException("El rol seleccionado no existe.");

            var user = new User
            {
                FullName = fullName,
                Email = email,
                RoleId = role.RoleId,
                IsActive = req.isActive,
                CreatedAt = DateTime.Now,
            };
            user.PasswordHash = _hasher.HashPassword(user, req.password!);

            _db.Users.Add(user);
            await _db.SaveChangesAsync();
            return user.UserId;
        }

        public async Task Update(int userId, UpdateUserRequest req, int currentUserId)
        {
            var user = await _db.Users.Include(u => u.Role).FirstOrDefaultAsync(u => u.UserId == userId)
                ?? throw new BusinessException("El usuario no existe.", StatusCodes.Status404NotFound);

            var fullName = (req.fullName ?? "").Trim();
            ValidateName(fullName);

            var newRole = await _db.Roles.FirstOrDefaultAsync(r => r.RoleId == req.roleId)
                ?? throw new BusinessException("El rol seleccionado no existe.");

            // Evita que el administrador se bloquee a sí mismo.
            if (userId == currentUserId && (!req.isActive || newRole.RoleId != user.RoleId))
                throw new BusinessException("No puedes desactivarte ni cambiar tu propio rol.");

            // Siempre debe quedar al menos un administrador activo.
            var losesAdmin = user.Role.Name == ClaimsPrincipalExtensions.AdminRole &&
                             (newRole.Name != ClaimsPrincipalExtensions.AdminRole || !req.isActive);
            if (losesAdmin && !await HasOtherActiveAdmin(userId))
                throw new BusinessException("Debe existir al menos un administrador activo.");

            user.FullName = fullName;
            user.RoleId = newRole.RoleId;
            user.IsActive = req.isActive;

            if (!string.IsNullOrWhiteSpace(req.newPassword))
            {
                AuthBusiness.ValidatePassword(req.newPassword);
                user.PasswordHash = _hasher.HashPassword(user, req.newPassword);
            }

            await _db.SaveChangesAsync();
        }

        public async Task Delete(int userId, int currentUserId)
        {
            if (userId == currentUserId)
                throw new BusinessException("No puedes eliminar tu propia cuenta.");

            var user = await _db.Users.Include(u => u.Role).FirstOrDefaultAsync(u => u.UserId == userId)
                ?? throw new BusinessException("El usuario no existe.", StatusCodes.Status404NotFound);

            if (user.Role.Name == ClaimsPrincipalExtensions.AdminRole && !await HasOtherActiveAdmin(userId))
                throw new BusinessException("Debe existir al menos un administrador activo.");

            // Con pedidos no se borra (se perdería el historial de ventas): se desactiva.
            if (await _db.Orders.AnyAsync(o => o.UserId == userId))
                throw new BusinessException("El usuario tiene pedidos registrados. Desactívalo en lugar de eliminarlo.", StatusCodes.Status409Conflict);

            _db.Users.Remove(user);
            await _db.SaveChangesAsync();
        }

        private Task<bool> HasOtherActiveAdmin(int exceptUserId) =>
            _db.Users.AnyAsync(u => u.UserId != exceptUserId && u.IsActive &&
                                    u.Role.Name == ClaimsPrincipalExtensions.AdminRole);

        private static void ValidateName(string fullName)
        {
            if (fullName.Length < 2 || fullName.Length > 150)
                throw new BusinessException("El nombre debe tener entre 2 y 150 caracteres.");
        }
    }
}
