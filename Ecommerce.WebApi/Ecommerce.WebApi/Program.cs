using System.Text;
using System.Threading.RateLimiting;
using Ecommerce.WebApi.Business;
using Ecommerce.WebApi.Data;
using Ecommerce.WebApi.Middleware;
using Ecommerce.WebApi.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"))
);
builder.Services.AddScoped<CategoryBusiness>();
builder.Services.AddScoped<ProductBusiness>();
builder.Services.AddScoped<OrderBusiness>();
builder.Services.AddScoped<AuthBusiness>();
builder.Services.AddScoped<UserBusiness>();
builder.Services.AddScoped<RoleBusiness>();
builder.Services.AddSingleton<TokenService>();
builder.Services.AddSingleton<EmailService>();

/// ---- Autenticación JWT ----
/// La clave NO va en el repositorio. Configúrala con:
///   dotnet user-secrets set "Jwt:Key" "<mínimo 32 caracteres>"
var jwtKey = builder.Configuration["Jwt:Key"];
if (string.IsNullOrWhiteSpace(jwtKey) || jwtKey.Length < 32)
    throw new InvalidOperationException(
        "Falta Jwt:Key (mínimo 32 caracteres). Usa: dotnet user-secrets set \"Jwt:Key\" \"<clave>\"");

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false; // conserva los nombres cortos: sub, email, name, role
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidateAudience = true,
            ValidAudience = builder.Configuration["Jwt:Audience"],
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(1),
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            NameClaimType = "name",
            RoleClaimType = "role",
        };
    });
builder.Services.AddAuthorization();

/// ---- Límite de intentos en login/registro (fuerza bruta) ----
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("auth", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }));
});

///conexion app Angular definimos el puerto y los metodos que se van a permitir
builder.Services.AddCors(options =>
{
    options.AddPolicy("mypolicy", policy =>
    {
        policy.WithOrigins("http://localhost:4200")
               .AllowAnyMethod()
               .AllowAnyHeader();
    });
});

var app = builder.Build();

// Roles base y administrador inicial (si hay AdminSeed:Password en User Secrets)
await DbSeeder.SeedAsync(app.Services);

///usamos la politica de cors que definimos en el inicio
/// (va primero para que TAMBIÉN las respuestas de error lleven las cabeceras CORS)
app.UseCors("mypolicy");

app.UseMiddleware<ExceptionMiddleware>();

app.UseStaticFiles();

// Configure the HTTP request pipeline.

app.UseHttpsRedirection();

app.UseRateLimiter();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
