using Ecommerce.WebApi.Entities;
using Ecommerce.WebApi.Extensions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Ecommerce.WebApi.Data
{
    /// <summary>
    /// Al arrancar: garantiza que existan los roles base y crea el administrador
    /// inicial si en la configuración (User Secrets) hay AdminSeed:Password.
    /// </summary>
    public static class DbSeeder
    {
        public static async Task SeedAsync(IServiceProvider services)
        {
            using var scope = services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var config = scope.ServiceProvider.GetRequiredService<IConfiguration>();
            var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("DbSeeder");

            foreach (var (name, description) in new[]
            {
                (ClaimsPrincipalExtensions.AdminRole, "Gestiona productos, ventas y usuarios"),
                (ClaimsPrincipalExtensions.ClientRole, "Compra productos y consulta sus pedidos"),
            })
            {
                if (!await db.Roles.AnyAsync(r => r.Name == name))
                    db.Roles.Add(new Role { Name = name, Description = description });
            }
            await db.SaveChangesAsync();

            var email = config["AdminSeed:Email"]?.Trim().ToLowerInvariant();
            var password = config["AdminSeed:Password"];
            var fullName = config["AdminSeed:FullName"] ?? "Admin";

            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            {
                logger.LogWarning("AdminSeed:Email/Password no configurados: no se crea el administrador inicial.");
                return;
            }

            if (await db.Users.AnyAsync(u => u.Email == email)) return;

            var adminRole = await db.Roles.FirstAsync(r => r.Name == ClaimsPrincipalExtensions.AdminRole);
            var admin = new User
            {
                FullName = fullName,
                Email = email,
                RoleId = adminRole.RoleId,
                IsActive = true,
                CreatedAt = DateTime.Now,
            };
            admin.PasswordHash = new PasswordHasher<User>().HashPassword(admin, password);

            db.Users.Add(admin);
            await db.SaveChangesAsync();
            logger.LogInformation("Administrador inicial creado: {Email}", email);
        }
    }
}
