# Base de datos

Scripts SQL para ejecutar **en orden** sobre `EcommerceDB`:

| Script | Qué hace |
|---|---|
| `01_usuarios_roles.sql` | Tablas `Role` y `User`, columna `Order.UserId`, roles `Admin` y `Cliente` |
| `02_contra_entrega.sql` | Datos de pago y entrega en `Order` (método de pago, estado, dirección, teléfono, observaciones) |

## Configuración local de la API (una sola vez)

Desde la carpeta `Ecommerce.WebApi/Ecommerce.WebApi`:

```bash
dotnet user-secrets init
dotnet user-secrets set "Jwt:Key" "<clave aleatoria de mínimo 32 caracteres>"
dotnet user-secrets set "AdminSeed:Password" "<contraseña del administrador>"
```

Al arrancar, la API crea el administrador (`AdminSeed:Email` de `appsettings.json`) si no existe.
Las claves viven en User Secrets, nunca en el repositorio.

## Recibo por correo (Gmail, gratis)

1. En la cuenta de Gmail que enviará los recibos activa la **verificación en dos pasos**.
2. Crea una **contraseña de aplicación** (Cuenta de Google → Seguridad → Contraseñas de aplicaciones). Son 16 letras.
3. Guárdalas como secretos (desde `Ecommerce.WebApi/Ecommerce.WebApi`):

```bash
dotnet user-secrets set "Email:User" "tucorreo@gmail.com"
dotnet user-secrets set "Email:Password" "las16letrasdelaclave"
```

Si no se configuran, la compra funciona igual y simplemente no se envía recibo.
