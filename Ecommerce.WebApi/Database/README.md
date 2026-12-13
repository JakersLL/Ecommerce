# Base de datos

Scripts SQL para ejecutar **en orden** sobre `EcommerceDB`:

| Script | Qué hace |
|---|---|
| `01_usuarios_roles.sql` | Tablas `Role` y `User`, columna `Order.UserId`, roles `Admin` y `Cliente` |

## Configuración local de la API (una sola vez)

Desde la carpeta `Ecommerce.WebApi/Ecommerce.WebApi`:

```bash
dotnet user-secrets init
dotnet user-secrets set "Jwt:Key" "<clave aleatoria de mínimo 32 caracteres>"
dotnet user-secrets set "AdminSeed:Password" "<contraseña del administrador>"
```

Al arrancar, la API crea el administrador (`AdminSeed:Email` de `appsettings.json`) si no existe.
Las claves viven en User Secrets, nunca en el repositorio.
