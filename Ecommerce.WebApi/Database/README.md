# Base de datos

Motor: **SQL Server** (por defecto `(localdb)\MSSQLLocalDB`, base `EcommerceDB`).

Scripts SQL para ejecutar **en orden**, con SQL Server Management Studio o la extensión de SQL Server de VS Code.
Todos son idempotentes: puedes ejecutarlos más de una vez sin dañar datos.

| Orden | Script | Qué hace |
|---|---|---|
| 1 | `00_esquema_base.sql` | Crea la base `EcommerceDB`, las tablas `Category`, `Product`, `Order`, `OrderDetail` y las 4 categorías iniciales |
| 2 | `01_usuarios_roles.sql` | Tablas `Role` y `User`, columna `Order.UserId`, roles `Admin` y `Cliente` |
| 3 | `02_contra_entrega.sql` | Datos de pago y entrega en `Order` (método de pago, estado, dirección, teléfono, observaciones) |

El administrador inicial **no** se crea con SQL: lo crea la API al arrancar (ver `docs/MANUAL_TECNICO.md`, sección Configuración).

## Configuración local de la API (una sola vez)

Desde la carpeta `Ecommerce.WebApi/Ecommerce.WebApi` (o en Visual Studio: clic derecho en el proyecto → *Administrar secretos de usuario*):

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
3. Guárdalas como secretos:

```bash
dotnet user-secrets set "Email:User" "tucorreo@gmail.com"
dotnet user-secrets set "Email:Password" "las16letrasdelaclave"
```

Si no se configuran, la compra funciona igual y simplemente no se envía recibo.
