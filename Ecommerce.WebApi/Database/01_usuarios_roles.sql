/* =====================================================================
   01_usuarios_roles.sql
   Proyecto: Ecommerce (Mi Tienda)
   Base de datos: EcommerceDB  (SQL Server / LocalDB)

   Qué hace:
     1. Crea la tabla [Role]  (Admin, Cliente)
     2. Crea la tabla [User]  (cuentas de usuario)
     3. Agrega [Order].UserId (opcional) para saber quién hizo cada orden
     4. Inserta los roles base

   Notas:
     - Es idempotente: puedes ejecutarlo varias veces sin error.
     - NO borra ni modifica datos existentes. Las órdenes actuales
       quedan con UserId = NULL (órdenes anteriores al login).
     - El usuario administrador NO se crea aquí: la contraseña debe
       guardarse con hash y eso lo hace la aplicación al arrancar
       (la clave del admin se toma de User Secrets, no del código).
   ===================================================================== */

USE [EcommerceDB];
GO

SET XACT_ABORT ON;
BEGIN TRANSACTION;

/* ---------------------------------------------------------------
   1. Tabla Role
   --------------------------------------------------------------- */
IF OBJECT_ID(N'dbo.[Role]', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.[Role]
    (
        RoleId      INT IDENTITY(1,1) NOT NULL,
        Name        NVARCHAR(50)      NOT NULL,
        Description NVARCHAR(200)     NULL,

        CONSTRAINT PK_Role      PRIMARY KEY (RoleId),
        CONSTRAINT UQ_Role_Name UNIQUE (Name)
    );
END;

/* ---------------------------------------------------------------
   2. Tabla User
   --------------------------------------------------------------- */
IF OBJECT_ID(N'dbo.[User]', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.[User]
    (
        UserId       INT IDENTITY(1,1) NOT NULL,
        FullName     NVARCHAR(150)     NOT NULL,
        Email        NVARCHAR(256)     NOT NULL,
        PasswordHash NVARCHAR(500)     NOT NULL,   -- hash, nunca la contraseña
        RoleId       INT               NOT NULL,
        IsActive     BIT               NOT NULL CONSTRAINT DF_User_IsActive  DEFAULT (1),
        CreatedAt    DATETIME          NOT NULL CONSTRAINT DF_User_CreatedAt DEFAULT (GETDATE()),

        CONSTRAINT PK_User       PRIMARY KEY (UserId),
        CONSTRAINT UQ_User_Email UNIQUE (Email),
        CONSTRAINT FK_User_Role  FOREIGN KEY (RoleId) REFERENCES dbo.[Role](RoleId)
    );

    CREATE INDEX IX_User_RoleId ON dbo.[User](RoleId);
END;

/* ---------------------------------------------------------------
   3. Order.UserId (opcional para no perder las órdenes existentes)
   --------------------------------------------------------------- */
IF COL_LENGTH(N'dbo.[Order]', N'UserId') IS NULL
BEGIN
    ALTER TABLE dbo.[Order] ADD UserId INT NULL;
END;

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Order_User')
BEGIN
    ALTER TABLE dbo.[Order]
        ADD CONSTRAINT FK_Order_User
        FOREIGN KEY (UserId) REFERENCES dbo.[User](UserId);
END;

IF NOT EXISTS (SELECT 1 FROM sys.indexes
               WHERE name = N'IX_Order_UserId' AND object_id = OBJECT_ID(N'dbo.[Order]'))
BEGIN
    CREATE INDEX IX_Order_UserId ON dbo.[Order](UserId);
END;

COMMIT TRANSACTION;
GO

/* ---------------------------------------------------------------
   4. Datos base: roles
   (va en un lote aparte para que las columnas ya existan)
   --------------------------------------------------------------- */
IF NOT EXISTS (SELECT 1 FROM dbo.[Role] WHERE Name = N'Admin')
    INSERT INTO dbo.[Role] (Name, Description)
    VALUES (N'Admin', N'Gestiona productos, ventas y usuarios');

IF NOT EXISTS (SELECT 1 FROM dbo.[Role] WHERE Name = N'Cliente')
    INSERT INTO dbo.[Role] (Name, Description)
    VALUES (N'Cliente', N'Compra productos y consulta sus pedidos');
GO

/* ---------------------------------------------------------------
   Verificación rápida
   --------------------------------------------------------------- */
SELECT RoleId, Name, Description FROM dbo.[Role];
SELECT COUNT(*) AS OrdenesSinUsuario FROM dbo.[Order] WHERE UserId IS NULL;
GO
