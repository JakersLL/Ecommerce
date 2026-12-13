using System.Security.Claims;
using Microsoft.IdentityModel.JsonWebTokens;

namespace Ecommerce.WebApi.Extensions
{
    public static class ClaimsPrincipalExtensions
    {
        public const string AdminRole = "Admin";
        public const string ClientRole = "Cliente";

        /// <summary>Id del usuario autenticado, tomado del token (claim "sub").</summary>
        public static int GetUserId(this ClaimsPrincipal principal)
        {
            var value = principal.FindFirstValue(JwtRegisteredClaimNames.Sub);
            return int.TryParse(value, out var id)
                ? id
                : throw new UnauthorizedAccessException("Token sin identificador de usuario.");
        }

        public static bool IsAdmin(this ClaimsPrincipal principal) =>
            principal.IsInRole(AdminRole);
    }
}
