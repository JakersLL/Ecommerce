using System.Net.Mail;
using Ecommerce.WebApi.Data;
using Ecommerce.WebApi.Dtos;
using Ecommerce.WebApi.Entities;
using Ecommerce.WebApi.Extensions;
using Ecommerce.WebApi.Middleware;
using Ecommerce.WebApi.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Ecommerce.WebApi.Business
{
    public class AuthBusiness(AppDbContext _db, TokenService _tokens)
    {
        private readonly PasswordHasher<User> _hasher = new();

        private const string InvalidCredentials = "Correo o contraseña incorrectos.";

        public async Task<AuthResponse> Register(RegisterRequest req)
        {
            var fullName = (req.fullName ?? "").Trim();
            var email = NormalizeEmail(req.email);
            var password = req.password ?? "";

            if (fullName.Length < 2 || fullName.Length > 150)
                throw new BusinessException("El nombre debe tener entre 2 y 150 caracteres.");
            if (!IsValidEmail(email))
                throw new BusinessException("El correo electrónico no es válido.");
            ValidatePassword(password);

            if (await _db.Users.AnyAsync(u => u.Email == email))
                throw new BusinessException("Ya existe una cuenta con ese correo.", StatusCodes.Status409Conflict);

            // El rol NUNCA viene del cliente: todo registro público es "Cliente".
            var role = await _db.Roles.FirstOrDefaultAsync(r => r.Name == ClaimsPrincipalExtensions.ClientRole)
                ?? throw new InvalidOperationException("No existe el rol 'Cliente'. Ejecuta 01_usuarios_roles.sql.");

            var user = new User
            {
                FullName = fullName,
                Email = email,
                RoleId = role.RoleId,
                IsActive = true,
                CreatedAt = DateTime.Now,
            };
            user.PasswordHash = _hasher.HashPassword(user, password);

            _db.Users.Add(user);
            await _db.SaveChangesAsync();

            return BuildResponse(user, role.Name);
        }

        public async Task<AuthResponse> Login(LoginRequest req)
        {
            var email = NormalizeEmail(req.email);

            var user = await _db.Users
                .Include(u => u.Role)
                .FirstOrDefaultAsync(u => u.Email == email);

            // Mismo mensaje para "no existe", "clave incorrecta" y "desactivado"
            // para no revelar qué correos están registrados.
            if (user is null || !user.IsActive)
                throw new BusinessException(InvalidCredentials, StatusCodes.Status401Unauthorized);

            var result = _hasher.VerifyHashedPassword(user, user.PasswordHash, req.password ?? "");
            if (result == PasswordVerificationResult.Failed)
                throw new BusinessException(InvalidCredentials, StatusCodes.Status401Unauthorized);

            if (result == PasswordVerificationResult.SuccessRehashNeeded)
            {
                user.PasswordHash = _hasher.HashPassword(user, req.password!);
                await _db.SaveChangesAsync();
            }

            return BuildResponse(user, user.Role.Name);
        }

        public string HashPassword(User user, string password) => _hasher.HashPassword(user, password);

        private AuthResponse BuildResponse(User user, string roleName)
        {
            var (token, expiresAt) = _tokens.Create(user, roleName);
            return new AuthResponse(token, expiresAt, user.UserId, user.FullName, user.Email, roleName);
        }

        private static string NormalizeEmail(string? email) => (email ?? "").Trim().ToLowerInvariant();

        private static bool IsValidEmail(string email)
        {
            if (email.Length == 0 || email.Length > 256) return false;
            return MailAddress.TryCreate(email, out var parsed) && parsed.Address == email;
        }

        private static void ValidatePassword(string password)
        {
            if (password.Length < 8)
                throw new BusinessException("La contraseña debe tener al menos 8 caracteres.");
            if (password.Length > 100)
                throw new BusinessException("La contraseña es demasiado larga.");
            if (!password.Any(char.IsLetter) || !password.Any(char.IsDigit))
                throw new BusinessException("La contraseña debe incluir letras y números.");
        }
    }
}
