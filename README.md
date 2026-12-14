# Mi Tienda — Ecommerce de productos cárnicos

Tienda virtual para la venta de chorizos, pavos, perniles y muchachos rellenos, con carrito de compras, pago contra entrega, recibo por correo, administración de productos, pedidos, usuarios y roles.

Proyecto académico — *Proyecto de software*, Ibero Americana. Autor: **Miguel Ángel Moreno Moreno**.

## Funcionalidades

- Catálogo por categorías y carrito con cálculo automático de subtotal, IVA (19 %) y total.
- Registro e inicio de sesión (JWT, contraseñas con hash) con roles **Admin** y **Cliente**.
- Finalizar compra con **pago contra entrega** y datos de entrega.
- **Recibo por correo** al confirmar el pedido.
- Historial de compras del cliente; el administrador ve todas las ventas y cambia su estado.
- Panel de administración de **usuarios y roles**; creación de productos con imagen.
- Botón de **WhatsApp** en productos y carrito.
- Diseño responsivo (celular, tablet y computador).

## Tecnologías

| Capa | Tecnología |
|---|---|
| Frontend | Angular 22 + Angular Material 22 |
| Backend | ASP.NET Core Web API (.NET 10), Entity Framework Core 10 |
| Base de datos | SQL Server (LocalDB por defecto) |
| Autenticación | JWT Bearer |

## Estructura

```
Ecommerce/                       Frontend Angular
Ecommerce.WebApi/
  Database/                      Scripts SQL (00, 01, 02) y README
  Ecommerce.WebApi/              API .NET
docs/
  MANUAL_USUARIO.md              Manual de usuario
  MANUAL_TECNICO.md              Manual técnico
```

## Puesta en marcha rápida

Requisitos: .NET SDK 10, Node.js (LTS) con Angular CLI, SQL Server o LocalDB.

1. **Base de datos:** ejecuta en orden `Ecommerce.WebApi/Database/00_esquema_base.sql`, `01_usuarios_roles.sql` y `02_contra_entrega.sql`.
2. **Secretos de la API** (desde `Ecommerce.WebApi/Ecommerce.WebApi`):
   ```bash
   dotnet user-secrets init
   dotnet user-secrets set "Jwt:Key" "<mínimo 32 caracteres>"
   dotnet user-secrets set "AdminSeed:Password" "<clave del administrador>"
   # Opcional, para el recibo por correo:
   dotnet user-secrets set "Email:User" "tucorreo@gmail.com"
   dotnet user-secrets set "Email:Password" "<contraseña de aplicación de 16 letras>"
   ```
3. **API:** `dotnet run` (queda en `http://localhost:5109`).
4. **Frontend:** en la carpeta `Ecommerce` ejecuta `npm install` y `ng serve`, y abre `http://localhost:4200`.

El administrador inicial es `admin@mitienda.com` con la contraseña de `AdminSeed:Password`.

## Documentación

- [Manual de usuario](docs/MANUAL_USUARIO.md)
- [Manual técnico](docs/MANUAL_TECNICO.md)
- [Scripts de base de datos](Ecommerce.WebApi/Database/README.md)

## Seguridad

Las claves (JWT, contraseña del administrador y del correo) **no se suben al repositorio**: se guardan en User Secrets o variables de entorno.
