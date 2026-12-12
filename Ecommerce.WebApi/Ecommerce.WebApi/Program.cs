
using Ecommerce.WebApi.Business;
using Ecommerce.WebApi.Data;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"))
);
builder.Services.AddScoped<CategoryBusiness>();
builder.Services.AddScoped<ProductBusiness>();
builder.Services.AddScoped<OrderBusiness>();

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

app.UseStaticFiles();

///usamos la politica de cors que definimos en el inicio

app.UseCors("mypolicy");

// Configure the HTTP request pipeline.

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
