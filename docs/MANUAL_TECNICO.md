# Manual técnico — Mi Tienda

Documentación para desarrolladores: arquitectura, instalación, configuración, base de datos, API, seguridad y mantenimiento.

**Contenido**

1. [Visión general](#1-visión-general)
2. [Arquitectura](#2-arquitectura)
3. [Estructura del repositorio](#3-estructura-del-repositorio)
4. [Instalación y ejecución](#4-instalación-y-ejecución)
5. [Configuración](#5-configuración)
6. [Base de datos](#6-base-de-datos)
7. [API REST](#7-api-rest)
8. [Reglas de negocio](#8-reglas-de-negocio)
9. [Seguridad](#9-seguridad)
10. [Servicio de correo](#10-servicio-de-correo)
11. [Frontend](#11-frontend)
12. [Pruebas manuales](#12-pruebas-manuales)
13. [Despliegue a producción](#13-despliegue-a-producción)
14. [Solución de problemas](#14-solución-de-problemas)
15. [Limitaciones conocidas y trabajo futuro](#15-limitaciones-conocidas-y-trabajo-futuro)
16. [Trazabilidad con los requisitos](#16-trazabilidad-con-los-requisitos)

---

## 1. Visión general

Aplicación web de comercio electrónico para productos cárnicos. Dos tipos de usuario:

- **Cliente:** consulta el catálogo, usa el carrito, confirma pedidos con pago contra entrega y ve su historial.
- **Administrador:** además crea productos, ve todas las ventas, cambia el estado de los pedidos y administra usuarios y roles.

| Capa | Tecnología | Versión |
|---|---|---|
| Frontend | Angular + Angular Material | 22.x |
| Lenguaje frontend | TypeScript | 6.0 |
| Backend | ASP.NET Core Web API | .NET 10 |
| Acceso a datos | Entity Framework Core (SQL Server) | 10.0.14 |
| Autenticación | JWT Bearer (`Microsoft.AspNetCore.Authentication.JwtBearer`) | 10.0.14 |
| Base de datos | SQL Server / LocalDB | — |
| Alertas UI | SweetAlert2 | 11.x |

## 2. Arquitectura

```mermaid
flowchart LR
    U[Navegador<br/>Angular :4200] -- HTTP + JWT --> API[API .NET :5109]
    API --> DB[(SQL Server<br/>EcommerceDB)]
    API --> FS[wwwroot/uploads/products<br/>imágenes]
    API -- SMTP 587 --> M[Gmail / SMTP]
```

Capas del backend (flujo de una petición):

```
Controller  ->  Business  ->  AppDbContext (EF Core)  ->  SQL Server
   │               │
   │               └── lanza BusinessException para errores de regla de negocio
   └── ExceptionMiddleware convierte la excepción en { "message": "..." }
```

- **Controllers:** reciben la petición, aplican `[Authorize]` y delegan.
- **Business:** reglas de negocio y validaciones (`AuthBusiness`, `ProductBusiness`, `OrderBusiness`, `UserBusiness`, `RoleBusiness`, `CategoryBusiness`).
- **Services:** infraestructura (`TokenService` para JWT, `EmailService` para recibos).
- **Data:** `AppDbContext` y `DbSeeder` (roles base y administrador inicial).

Orden del pipeline HTTP (`Program.cs`): CORS → ExceptionMiddleware → archivos estáticos → HTTPS redirect → RateLimiter → Authentication → Authorization → Controllers. CORS va primero para que también las respuestas de error lleven las cabeceras CORS.

## 3. Estructura del repositorio

```
.
├── README.md
├── docs/
│   ├── MANUAL_USUARIO.md
│   └── MANUAL_TECNICO.md
├── Ecommerce/                          # Frontend Angular
│   ├── angular.json, package.json
│   ├── public/                         # recursos estáticos
│   └── src/
│       ├── environments/               # environment.ts / environment.development.ts
│       └── app/
│           ├── components/             # product-card, whatsapp-button
│           ├── guards/                 # authGuard, adminGuard
│           ├── interceptors/           # authInterceptor (agrega el JWT)
│           ├── interfaces/             # DTOs/tipos TypeScript
│           ├── layout/                 # barra superior y menú de usuario
│           ├── pages/                  # una carpeta por pantalla
│           ├── services/               # auth, cart, category, product, order, admin
│           └── utils/                  # http-error.ts
└── Ecommerce.WebApi/
    ├── Database/                       # scripts SQL 00, 01, 02 y README
    └── Ecommerce.WebApi/               # API .NET
        ├── Program.cs
        ├── appsettings.json
        ├── Business/  Controllers/  Data/  Dtos/  Entities/
        ├── Extensions/  Middleware/  Services/
        ├── Ecommerce.WebApi.http       # pruebas manuales de la API
        └── wwwroot/uploads/products/   # imágenes de productos
```

## 4. Instalación y ejecución

### 4.1 Requisitos

- .NET SDK 10
- Node.js LTS y Angular CLI (`npm i -g @angular/cli`)
- SQL Server o SQL Server LocalDB
- Visual Studio 2022+ / VS Code (opcional)

### 4.2 Base de datos

Ejecuta en orden, sobre `(localdb)\MSSQLLocalDB`:

1. `Ecommerce.WebApi/Database/00_esquema_base.sql`
2. `Ecommerce.WebApi/Database/01_usuarios_roles.sql`
3. `Ecommerce.WebApi/Database/02_contra_entrega.sql`

Son idempotentes. El proyecto **no usa migraciones de EF Core**: el modelo se mantiene a mano en `AppDbContext` y los cambios de esquema se versionan como scripts numerados (`03_...`, `04_...`).

### 4.3 Secretos de la API

Desde `Ecommerce.WebApi/Ecommerce.WebApi`:

```bash
dotnet user-secrets init
dotnet user-secrets set "Jwt:Key" "<clave aleatoria de 32+ caracteres>"
dotnet user-secrets set "AdminSeed:Password" "<clave del administrador>"
dotnet user-secrets set "Email:User" "<cuenta Gmail remitente>"          # opcional
dotnet user-secrets set "Email:Password" "<contraseña de aplicación>"     # opcional
```

En Visual Studio: clic derecho en el proyecto → *Administrar secretos de usuario*.

### 4.4 Ejecutar

```bash
# API  (http://localhost:5109)
cd Ecommerce.WebApi/Ecommerce.WebApi
dotnet run

# Frontend (http://localhost:4200)
cd Ecommerce
npm install
ng serve
```

Al arrancar, la API crea los roles `Admin` y `Cliente` si faltan y, si hay `AdminSeed:Password`, el administrador `AdminSeed:Email` (por defecto `admin@mitienda.com`).

## 5. Configuración

### 5.1 API (`appsettings.json` + User Secrets / variables de entorno)

| Clave | Secreto | Por defecto | Descripción |
|---|---|---|---|
| `ConnectionStrings:DefaultConnection` | — | LocalDB, `EcommerceDB`, autenticación de Windows | Cadena de conexión |
| `ImageSettings:ProductsFolder` | — | `uploads/products` | Carpeta (dentro de `wwwroot`) donde se guardan las imágenes |
| `Jwt:Key` | **Sí** | — (obligatoria) | Clave de firma HMAC-SHA256, mínimo 32 caracteres. Sin ella la API no arranca |
| `Jwt:Issuer` | — | `EcommerceApi` | Emisor del token |
| `Jwt:Audience` | — | `EcommerceApp` | Audiencia del token |
| `Jwt:ExpireMinutes` | — | `120` | Vigencia del token |
| `AdminSeed:Email` | — | `admin@mitienda.com` | Correo del administrador inicial |
| `AdminSeed:FullName` | — | `Admin` | Nombre del administrador inicial |
| `AdminSeed:Password` | **Sí** | — | Si falta, no se crea el administrador |
| `Email:Host` | — | `smtp.gmail.com` | Servidor SMTP |
| `Email:Port` | — | `587` | Puerto (STARTTLS) |
| `Email:FromName` | — | `Mi Tienda` | Nombre del remitente |
| `Email:User` | **Sí** | — | Usuario SMTP. Si falta, no se envían recibos |
| `Email:Password` | **Sí** | — | Contraseña (para Gmail: contraseña de aplicación de 16 letras) |
| `Email:From` | — | = `Email:User` | Dirección remitente (obligatoria si el usuario SMTP no es un correo) |

En producción las claves se pasan como variables de entorno con doble guion bajo: `Jwt__Key`, `Email__Password`, `ConnectionStrings__DefaultConnection`.

### 5.2 Frontend (`src/environments`)

| Clave | Descripción |
|---|---|
| `apiUrl` | URL base de la API, por ejemplo `http://localhost:5109/api` |
| `whatsappNumber` | Número del negocio para el botón de WhatsApp (código de país + número, sin `+`) |
| `production` | Indicador de entorno |

`ng build` (producción) usa `environment.ts`; el modo desarrollo lo reemplaza por `environment.development.ts`. Si cambias la URL de la API, edita **ambos** archivos.

### 5.3 CORS

Configurado en `Program.cs` (política `mypolicy`) para el origen `http://localhost:4200`. Al desplegar, cambia ese origen por el dominio real del frontend.

## 6. Base de datos

### 6.1 Diagrama entidad-relación

```mermaid
erDiagram
    Role ||--o{ User : "tiene"
    User ||--o{ Order : "realiza"
    Order ||--|{ OrderDetail : "contiene"
    Product ||--o{ OrderDetail : "aparece en"
    Category ||--o{ Product : "clasifica"

    Role {
        int RoleId PK
        nvarchar50 Name UK
        nvarchar200 Description
    }
    User {
        int UserId PK
        nvarchar150 FullName
        nvarchar256 Email UK
        nvarchar500 PasswordHash
        int RoleId FK
        bit IsActive
        datetime CreatedAt
    }
    Category {
        int CategoryId PK
        nvarchar100 Icon
        nvarchar100 Name
    }
    Product {
        int ProductId PK
        int CategoryId FK
        nvarchar150 Name
        decimal Price
        int StockQuantity
        nvarchar255 Image
        datetime CreatedAt
    }
    Order {
        int OrderId PK
        decimal totalAmount
        datetime OrderDate
        int UserId FK
        nvarchar30 PaymentMethod
        nvarchar30 Status
        nvarchar150 DeliveryName
        nvarchar30 DeliveryPhone
        nvarchar250 DeliveryAddress
        nvarchar500 Notes
    }
    OrderDetail {
        int OrderDetailId PK
        int OrderId FK
        int ProductId FK
        int Quantity
        decimal UnitPrice
    }
```

### 6.2 Notas de diseño

- `Order.UserId` es **opcional**: las órdenes creadas antes del login quedan con `NULL` y se muestran como «Sin registro».
- `OrderDetail.UnitPrice` guarda el precio **al momento de la compra**; cambiar el precio de un producto no altera el historial.
- `Order.PaymentMethod` vale `ContraEntrega` (único método soportado); `Order.Status` vale `Pendiente`, `En camino`, `Entregado` o `Cancelado`.
- `User.PasswordHash` guarda el hash (con sal) generado por `PasswordHasher`; nunca la contraseña.
- `Product.Image` guarda solo el nombre de archivo (un GUID + extensión); el archivo está en `wwwroot/uploads/products`.
- Los nombres de tablas son singulares (`User`, `Order`), por eso se usan con corchetes en SQL.

### 6.3 Cómo cambiar el esquema

1. Escribe un script `NN_descripcion.sql` idempotente en `Ecommerce.WebApi/Database`.
2. Actualiza la entidad en `Entities/` y su configuración en `AppDbContext.OnModelCreating`.
3. Documenta el script en `Database/README.md`.

## 7. API REST

Base: `http://localhost:5109/api`. Contenido JSON salvo `product/create` (multipart). Las rutas protegidas requieren la cabecera `Authorization: Bearer <token>`.

### 7.1 Endpoints

| Método | Ruta | Acceso | Descripción |
|---|---|---|---|
| POST | `/auth/register` | Público* | Crea una cuenta de **Cliente** y devuelve la sesión |
| POST | `/auth/login` | Público* | Inicia sesión y devuelve el token |
| GET | `/category/getAll` | Público | Lista de categorías |
| GET | `/product/getAll?categoryId=0` | Público | Productos (`0` = todos) |
| POST | `/product/create` | **Admin** | Crea un producto con imagen (`multipart/form-data`) |
| POST | `/order/create` | Autenticado | Crea un pedido con pago contra entrega |
| GET | `/order/getAll` | Autenticado | Cliente: sus pedidos. Admin: todos |
| PUT | `/order/{orderId}/status` | **Admin** | Cambia el estado del pedido |
| GET | `/admin/users` | **Admin** | Lista de usuarios |
| POST | `/admin/users` | **Admin** | Crea un usuario |
| PUT | `/admin/users/{userId}` | **Admin** | Edita nombre, rol, estado y (opcional) contraseña |
| DELETE | `/admin/users/{userId}` | **Admin** | Elimina un usuario |
| GET | `/admin/roles` | **Admin** | Lista de roles con conteo de usuarios |
| POST | `/admin/roles` | **Admin** | Crea un rol |
| DELETE | `/admin/roles/{roleId}` | **Admin** | Elimina un rol |

\* Limitados a **10 peticiones por minuto por IP** (política `auth`); superado el límite responde `429`.

### 7.2 Contratos principales

**`POST /auth/register`**
```json
{ "fullName": "Ana Pérez", "email": "ana@correo.com", "password": "Clave12345" }
```
**`POST /auth/login`**
```json
{ "email": "ana@correo.com", "password": "Clave12345" }
```
**Respuesta de ambos**
```json
{
  "token": "eyJhbGciOi...",
  "expiresAt": "2026-12-13T20:00:00Z",
  "userId": 5,
  "fullName": "Ana Pérez",
  "email": "ana@correo.com",
  "role": "Cliente"
}
```

**`POST /order/create`** — el cliente envía solo producto y cantidad; **nunca** precios ni total.
```json
{
  "details": [ { "productId": 1, "quantity": 2 } ],
  "paymentMethod": "ContraEntrega",
  "deliveryName": "Ana Pérez",
  "deliveryPhone": "3001234567",
  "deliveryAddress": "Cra 10 # 23-45",
  "notes": "Entregar en portería"
}
```
Respuesta: `{ "orderId": 14, "receiptQueued": true }` (`receiptQueued` indica que el recibo quedó en cola de envío).

**`GET /order/getAll`** → lista de
```json
{
  "orderId": 14, "date": "13-12-2026 13:26:05", "totalAmount": 12500.00,
  "customerName": "Ana Pérez", "paymentMethod": "ContraEntrega", "status": "Pendiente",
  "deliveryName": "...", "deliveryPhone": "...", "deliveryAddress": "...", "notes": "...",
  "details": [ { "imageUrl": "http://.../uploads/products/x.png", "productName": "Chorizo Picante", "quantity": 5, "total": 12500.00 } ]
}
```

**`PUT /order/{id}/status`** → `{ "status": "En camino" }` · respuesta `204`.

**`POST /product/create`** (form-data): `categoryId`, `name`, `price`, `stockQuantity`, `image` (archivo).

**`POST /admin/users`** → `{ fullName, email, password, roleId, isActive }` · **`PUT /admin/users/{id}`** → `{ fullName, roleId, isActive, newPassword }` (`newPassword` opcional).

**`POST /admin/roles`** → `{ "name": "Vendedor", "description": "..." }`.

### 7.3 Formato de errores

Los errores de negocio y de seguridad devuelven JSON `{ "message": "texto legible" }`.

| Código | Cuándo |
|---|---|
| 400 | Validación o regla de negocio (datos inválidos, stock insuficiente, método de pago no válido) |
| 401 | Sin token, token vencido o credenciales incorrectas |
| 403 | Autenticado pero sin el rol necesario |
| 404 | Recurso inexistente |
| 409 | Conflicto (correo repetido, estado final, usuario con pedidos, rol en uso) |
| 429 | Demasiados intentos en login/registro |
| 500 | Error inesperado (se registra en el log; al cliente solo llega un mensaje genérico) |

Hay una colección de pruebas lista en `Ecommerce.WebApi/Ecommerce.WebApi/Ecommerce.WebApi.http`.

## 8. Reglas de negocio

**Precios e IVA.** Los precios almacenados **ya incluyen IVA (19 %)**. Subtotal = total / 1,19; IVA = total − subtotal. El frontend y el recibo usan la misma fórmula.

**Creación de pedido** (`OrderBusiness.Create`), dentro de una transacción:
1. Valida método de pago (solo `ContraEntrega`), datos de entrega (nombre 2–150, teléfono de 7 a 20 caracteres (dígitos, +, paréntesis, guion o espacios), dirección 5–250, observaciones hasta 500) y que el carrito no esté vacío.
2. Une líneas repetidas del mismo producto y exige cantidades > 0.
3. Lee los productos de la base de datos; si alguno no existe, rechaza.
4. Descuenta el stock con un `UPDATE ... WHERE StockQuantity >= cantidad` por producto. Si no alcanza, revierte todo y responde `No hay stock suficiente de "…"`. Esto evita ventas por encima del inventario aunque dos clientes compren a la vez.
5. Toma el **precio de la base de datos** (no del navegador) y calcula el total en el servidor.
6. Guarda orden y detalle, confirma la transacción y deja el recibo en cola.

**Estados del pedido** (`OrderBusiness.UpdateStatus`): `Pendiente` → `En camino` → `Entregado`, o `Cancelado`. `Entregado` y `Cancelado` son finales. Al pasar a `Cancelado` se devuelven las unidades al inventario dentro de una transacción.

**Usuarios** (`UserBusiness`):
- Un administrador no puede eliminarse, desactivarse ni cambiar su propio rol.
- Siempre debe quedar al menos un administrador activo.
- Un usuario con pedidos no se elimina (conserva el historial): se desactiva.
- Un usuario desactivado no puede iniciar sesión.

**Roles** (`RoleBusiness`): `Admin` y `Cliente` son de sistema y no se eliminan; un rol con usuarios asignados tampoco. Los permisos se evalúan por **nombre de rol** (`Admin` / `Cliente`): un rol personalizado tiene los permisos de un cliente.

**Productos** (`ProductBusiness`): nombre 2–150 caracteres, precio > 0, cantidad ≥ 0, categoría existente, imagen obligatoria (JPG/JPEG/PNG/WEBP, máximo 5 MB). El archivo se guarda con nombre GUID para evitar colisiones y rutas manipuladas.

## 9. Seguridad

| Aspecto | Implementación |
|---|---|
| Contraseñas | `PasswordHasher<User>` (hash con sal aleatoria, formato de ASP.NET Core Identity). Se rehashea si el algoritmo se actualiza |
| Sesión | JWT firmado con HMAC-SHA256; claims `sub`, `email`, `name`, `role`; vigencia configurable (120 min) |
| Autorización | `[Authorize]` y `[Authorize(Roles = "Admin")]` en el **servidor**; los guards de Angular solo mejoran la experiencia |
| Pedidos | El usuario se toma del **token**, nunca de un parámetro; el cliente solo lee sus pedidos |
| Registro público | Siempre crea rol `Cliente`; el rol no viene del navegador |
| Precios y stock | Calculados y validados en el servidor |
| Enumeración de usuarios | Mismo mensaje para correo inexistente, clave incorrecta o usuario inactivo |
| Fuerza bruta | Límite de 10 intentos/min por IP en `/auth/*` (`429`) |
| Subida de archivos | Lista blanca de extensiones, límite de 5 MB y nombre generado por el servidor |
| Secretos | `Jwt:Key`, claves de correo y del administrador solo en User Secrets / variables de entorno; `.gitignore` excluye `appsettings.Development/Production.json`, `*.mdf`, `*.bak` |
| Inyección SQL | Consultas con EF Core parametrizadas |
| Inyección HTML en correos | Todo texto de usuario se codifica (`HtmlEncode`) en la plantilla del recibo |
| Redirecciones | El login solo acepta `returnUrl` internos (que empiecen por `/`) |
| Errores | `ExceptionMiddleware`: detalle solo en el log; el cliente recibe mensaje genérico en errores 500 |

## 10. Servicio de correo

`EmailService` envía el recibo por SMTP con `System.Net.Mail.SmtpClient` (STARTTLS, puerto 587).

- **Destinatario:** el correo registrado del usuario que compra, leído de la base de datos.
- **Envío en segundo plano** (`Task.Run`): no retrasa la respuesta y un fallo del correo **no deshace** la compra. Los errores quedan en el log como `No se pudo enviar el recibo de la orden N`.
- **Sin credenciales** (`Email:User`/`Email:Password`) no se envía nada y se registra una advertencia; `receiptQueued` vale `false`.
- **Plantilla:** HTML con estilos en línea (orden, fecha, productos, subtotal, IVA, total, datos de entrega y aviso de contra entrega).

**Gmail:** requiere verificación en dos pasos y una **contraseña de aplicación** de 16 letras en `Email:Password` (no la contraseña normal). Las cuentas nuevas pueden ser restringidas por Google; en ese caso la conexión se cierra durante el envío (`Unable to read data from the transport connection`). Alternativa gratuita: **Brevo** (SMTP `smtp-relay.brevo.com:587`, usuario y clave SMTP propios y `Email:From` con un remitente verificado). No requiere cambios de código, solo de configuración.

## 11. Frontend

### 11.1 Rutas (`app.routes.ts`)

| Ruta | Pantalla | Protección |
|---|---|---|
| `/` | Catálogo y categorías | — |
| `/cart` | Carrito | — |
| `/checkout` | Finalizar compra (pago contra entrega) | `authGuard` |
| `/login`, `/register` | Acceso | — |
| `/purchase` | Mis compras / Ventas (admin) | `authGuard` |
| `/newproduct` | Crear producto | `adminGuard` |
| `/admin` | Usuarios y roles | `adminGuard` |
| `**` | Redirige a `/` | — |

### 11.2 Servicios y piezas transversales

| Pieza | Responsabilidad |
|---|---|
| `AuthService` | Sesión en una *signal*, guardada en `localStorage` (`ecommerce.session`); descarta tokens vencidos al cargar; expone `isLoggedIn`, `isAdmin`, `user`, `token` |
| `authInterceptor` | Agrega `Authorization: Bearer` solo a peticiones hacia `apiUrl`; ante un `401` en rutas protegidas cierra sesión y envía a `/login?returnUrl=…` |
| `authGuard` / `adminGuard` | Redirigen a `/login` (con `returnUrl`) o al inicio |
| `CartService` | Carrito en memoria con *signals* (agregar, aumentar, disminuir, quitar, vaciar) |
| `ProductService`, `CategoryService`, `OrderService`, `AdminService` | Llamadas HTTP a la API |
| `getErrorMessage()` | Convierte errores HTTP en texto para el usuario (`message` de la API, 0/403/429, errores de validación) |
| `WhatsappButtonComponent` | Botón flotante; recibe `message` y arma `https://wa.me/<número>?text=<mensaje codificado>` |

Convenciones: componentes *standalone*, estado con *signals*, formularios con **Signal Forms** (`@angular/forms/signals`), UI con Angular Material y alertas con SweetAlert2.

### 11.3 Comandos útiles

```bash
ng serve                 # desarrollo en :4200
ng build                 # compilación de producción (dist/)
ng build --configuration development
```

## 12. Pruebas manuales

No hay pruebas automatizadas; esta lista cubre los criterios de aceptación.

| # | Prueba | Resultado esperado |
|---|---|---|
| 1 | Abrir `/` | Productos con imagen, nombre y precio (CA-01) |
| 2 | Filtrar por categoría | Solo los productos de esa categoría (CA-02) |
| 3 | Agregar el mismo producto dos veces | La cantidad sube a 2 (CA-03) |
| 4 | Usar +, − y papelera | Cantidades y totales se actualizan; en 0 el producto sale (CA-04, CA-05) |
| 5 | Registrarse con contraseña débil (`abc`) | Mensaje de validación (CA-10, CA-15) |
| 6 | Registrarse y entrar | Saludo «Hola, nombre» (CA-10, CA-11) |
| 7 | «Terminar compra» sin sesión | Lleva a login y vuelve a checkout con el carrito (CA-13) |
| 8 | Confirmar pedido con teléfono vacío | Error en rojo; no se crea la orden |
| 9 | Confirmar pedido válido | Alerta con n.º de orden, carrito vacío, recibo en el correo (CA-06, CA-13) |
| 10 | Comprar más unidades que el stock | Mensaje de stock insuficiente; el stock no cambia |
| 11 | «Mis compras» como cliente | Solo sus órdenes con fecha, productos, cantidades y total (CA-07, CA-12) |
| 12 | Entrar a `/newproduct` o `/admin` como cliente | Redirige al inicio (CA-12) |
| 13 | Llamar `POST /product/create` sin token | `401` (CA-15) |
| 14 | Crear producto como admin | Aparece en el catálogo (CA-08, CA-09) |
| 15 | Subir un archivo `.exe` como imagen | Rechazado |
| 16 | «Ventas» como admin | Todas las órdenes con nombre del cliente (HU-18) |
| 17 | Cancelar una orden | El stock de sus productos aumenta |
| 18 | Admin intenta desactivarse o borrarse | Rechazado |
| 19 | Eliminar usuario con pedidos | Rechazado: se sugiere desactivarlo |
| 20 | Probar en 390 px y 768 px de ancho | La interfaz se reorganiza (CA-14) |

## 13. Despliegue a producción

Lista mínima de verificación:

1. **Variables de entorno:** `Jwt__Key` (nueva y aleatoria), `ConnectionStrings__DefaultConnection`, `AdminSeed__Password`, `Email__*`.
2. **CORS:** cambiar `http://localhost:4200` por el dominio del frontend en `Program.cs`.
3. **Frontend:** poner la URL real en `apiUrl` (ambos archivos de `environments`) y ejecutar `ng build`; servir `dist/` desde un servidor web o hosting estático.
4. **HTTPS:** publicar la API detrás de HTTPS (el middleware de redirección ya está activo; en desarrollo avisa que no encuentra puerto https).
5. **Base de datos:** ejecutar los scripts 00, 01 y 02 en el servidor SQL y usar un usuario de base de datos con permisos mínimos.
6. **Imágenes:** `wwwroot/uploads/products` debe ser una carpeta persistente con permiso de escritura (hacer copia de seguridad).
7. **Correo:** para volumen real usar un servicio transaccional (Brevo, SendGrid, etc.) con dominio propio verificado, no una cuenta Gmail personal.
8. **Administrador:** cambiar la contraseña inicial y no dejar `AdminSeed:Password` en el servidor tras el primer arranque.

## 14. Solución de problemas

| Síntoma | Causa probable | Solución |
|---|---|---|
| La API no arranca: «Falta Jwt:Key» | No hay secreto o mide menos de 32 caracteres | `dotnet user-secrets set "Jwt:Key" "…"` |
| `Invalid object name 'User'` / `'Role'` / columna inexistente | Faltan scripts SQL | Ejecutar 01 y 02 sobre `EcommerceDB` |
| El navegador muestra error CORS o «status 0» | API apagada o puerto distinto | Verificar `http://localhost:5109` y `apiUrl` |
| Siempre redirige a `/login` | Token vencido (2 h) o cerrado | Iniciar sesión de nuevo |
| No existe el administrador | Falta `AdminSeed:Password` al primer arranque | Configurarlo y reiniciar la API |
| No llega el recibo | Sin credenciales, clave de Gmail incorrecta o cuenta restringida | Ver el log (`EmailService`); revisar Spam; ver sección 10 |
| `Unable to read data from the transport connection` | Gmail cierra la conexión (cuenta nueva/restringida) o un antivirus la intercepta | Usar otra cuenta con 2 pasos activos o Brevo |
| Cambié `secrets.json` y no pasa nada | Los secretos se leen solo al iniciar | Reiniciar la API |
| `429` en login | Más de 10 intentos por minuto desde la IP | Esperar un minuto |
| Imágenes de productos no cargan | `ImageSettings:ProductsFolder` o permisos de `wwwroot/uploads` | Revisar la carpeta y la URL base de la API |

Los registros (logs) de la API aparecen en la consola; en Visual Studio, en *Ver → Salida* (Mostrar salida de: Depurar). Buscar `EmailService` para el correo.

## 15. Limitaciones conocidas y trabajo futuro

**Limitaciones actuales**
- El **carrito está solo en memoria**: se pierde al recargar la página o cerrar el navegador.
- El token JWT se guarda en `localStorage` (expuesto si hubiera una vulnerabilidad XSS) y no hay *refresh token*: al vencer hay que iniciar sesión otra vez.
- Los **roles personalizados** no tienen permisos propios: solo `Admin` y `Cliente` otorgan acceso.
- No hay recuperación de contraseña por correo ni verificación del correo al registrarse (el administrador puede asignar una contraseña nueva).
- Un cliente no puede cancelar su propio pedido; lo hace el administrador.
- Sin paginación en listados de productos, pedidos y usuarios.
- Sin pruebas automatizadas ni integración continua.
- El límite de intentos (rate limit) es en memoria de un solo servidor.
- Las imágenes se guardan en disco local, no en almacenamiento de objetos.
- Envío de correo con `SmtpClient` (API clásica) y en segundo plano sin cola persistente: si la aplicación se detiene en ese instante, ese recibo se pierde.

**Trabajo futuro**
- Pagos digitales (previstos para versiones posteriores).
- Persistir el carrito (localStorage o servidor) y validar stock desde el carrito.
- Permisos granulares por rol (políticas de autorización).
- Recuperación de contraseña y verificación de correo.
- Notificar por correo los cambios de estado del pedido.
- Reportes de ventas e inventario.
- Pruebas unitarias (xUnit) y de interfaz (Cypress/Playwright), e integración continua.
- Migrar a EF Core Migrations y a un proveedor de correo transaccional.

## 16. Trazabilidad con los requisitos

| Criterio | Funcionalidad | Dónde se implementa |
|---|---|---|
| CA-01, CA-02 | Catálogo y categorías | `ProductListPage`, `product/getAll`, `category/getAll` |
| CA-03, CA-04, CA-05 | Carrito y cálculo automático | `CartService`, `CartPage` |
| CA-06 | Registro de pedidos | `OrderBusiness.Create`, `CheckoutPage` |
| CA-07 | Historial de compras | `PurchasePage`, `order/getAll` |
| CA-08, CA-09 | Creación de productos y catálogo | `NewProductPage`, `ProductBusiness.Create` |
| CA-10, CA-11 | Registro e inicio de sesión | `AuthBusiness`, `LoginPage`, `RegisterPage` |
| CA-12 | Roles y permisos | `[Authorize(Roles)]`, guards, filtro por usuario en `GetAll` |
| CA-13 | Pago contra entrega | `CheckoutPage`, campos de entrega en `Order` |
| CA-14 | Diseño responsivo | Angular Material + CSS adaptable |
| CA-15 | Seguridad | Hash de contraseñas, JWT, validaciones, restricción de funciones admin |
| CA-16 | Rendimiento | Consultas con `AsNoTracking`; catálogo en una sola petición |
| HU-18 | Admin consulta todas las órdenes | `PurchasePage` (modo admin) |
| HU-19 | Panel de usuarios y roles | `AdminPage`, `AdminController`, `UserBusiness`, `RoleBusiness` |
| Extra | Recibo por correo, estados de pedido, botón de WhatsApp | `EmailService`, `OrderBusiness.UpdateStatus`, `WhatsappButtonComponent` |
