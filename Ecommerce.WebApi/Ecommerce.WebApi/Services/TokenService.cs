using System.Text;
using Ecommerce.WebApi.Entities;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Ecommerce.WebApi.Services
{
    public class TokenService(IConfiguration _config)
    {
        public (string Token, DateTime ExpiresAt) Create(User user, string roleName)
        {
            var key = _config["Jwt:Key"]
                ?? throw new InvalidOperationException("Falta la configuración Jwt:Key.");
            var minutes = int.TryParse(_config["Jwt:ExpireMinutes"], out var m) ? m : 120;
            var expiresAt = DateTime.UtcNow.AddMinutes(minutes);

            var descriptor = new SecurityTokenDescriptor
            {
                Subject = new System.Security.Claims.ClaimsIdentity(new[]
                {
                    new System.Security.Claims.Claim(JwtRegisteredClaimNames.Sub, user.UserId.ToString()),
                    new System.Security.Claims.Claim(JwtRegisteredClaimNames.Email, user.Email),
                    new System.Security.Claims.Claim("name", user.FullName),
                    new System.Security.Claims.Claim("role", roleName),
                }),
                Issuer = _config["Jwt:Issuer"],
                Audience = _config["Jwt:Audience"],
                Expires = expiresAt,
                SigningCredentials = new SigningCredentials(
                    new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)),
                    SecurityAlgorithms.HmacSha256)
            };

            var token = new JsonWebTokenHandler().CreateToken(descriptor);
            return (token, expiresAt);
        }
    }
}
