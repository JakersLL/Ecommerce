/* =====================================================================
   00_esquema_base.sql
   Proyecto: Ecommerce (Mi Tienda)

   Crea la base de datos EcommerceDB y las tablas originales:
     Category, Product, Order, OrderDetail
   y las 4 categorías iniciales.

   Orden de ejecución para una instalación nueva:
     00_esquema_base.sql  ->  01_usuarios_roles.sql  ->  02_contra_entrega.sql

   - Idempotente: si la base o las tablas ya existen, no hace nada.
     Es seguro ejecutarlo sobre una base que ya tienes funcionando.
   - Las categorías solo se insertan si la tabla Category está vacía.
   - Servidor esperado: (localdb)\MSSQLLocalDB (ver appsettings.json)
   ===================================================================== */

IF DB_ID(N'EcommerceDB') IS NULL
    CREATE DATABASE [EcommerceDB];
GO

USE [EcommerceDB];
GO

/* ---------------------------------------------------------------
   Category
   Icon = nombre de un ícono de Material (se muestra en el menú lateral)
   --------------------------------------------------------------- */
IF OBJECT_ID(N'dbo.[Category]', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.[Category]
    (
        CategoryId INT IDENTITY(1,1) NOT NULL,
        Icon       NVARCHAR(100)     NOT NULL,
        Name       NVARCHAR(100)     NOT NULL,
        CONSTRAINT PK_Category PRIMARY KEY (CategoryId)
    );
END;
GO

/* ---------------------------------------------------------------
   Product
   Image = nombre del archivo guardado en wwwroot/uploads/products
   --------------------------------------------------------------- */
IF OBJECT_ID(N'dbo.[Product]', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.[Product]
    (
        ProductId     INT IDENTITY(1,1) NOT NULL,
        CategoryId    INT               NOT NULL,
        Name          NVARCHAR(150)     NOT NULL,
        Price         DECIMAL(18,2)     NOT NULL,   -- el precio ya incluye IVA (19%)
        StockQuantity INT               NOT NULL,
        Image         NVARCHAR(255)     NULL,
        CreatedAt     DATETIME          NOT NULL CONSTRAINT DF_Product_CreatedAt DEFAULT (GETDATE()),
        CONSTRAINT PK_Product          PRIMARY KEY (ProductId),
        CONSTRAINT FK_Product_Category FOREIGN KEY (CategoryId) REFERENCES dbo.[Category](CategoryId)
    );
END;
GO

/* ---------------------------------------------------------------
   Order  (los datos de usuario y de entrega se agregan en 01_ y 02_)
   --------------------------------------------------------------- */
IF OBJECT_ID(N'dbo.[Order]', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.[Order]
    (
        OrderId     INT IDENTITY(1,1) NOT NULL,
        totalAmount DECIMAL(18,2)     NOT NULL,
        OrderDate   DATETIME          NOT NULL CONSTRAINT DF_Order_OrderDate DEFAULT (GETDATE()),
        CONSTRAINT PK_Order PRIMARY KEY (OrderId)
    );
END;
GO

/* ---------------------------------------------------------------
   OrderDetail
   --------------------------------------------------------------- */
IF OBJECT_ID(N'dbo.[OrderDetail]', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.[OrderDetail]
    (
        OrderDetailId INT IDENTITY(1,1) NOT NULL,
        OrderId       INT               NOT NULL,
        ProductId     INT               NOT NULL,
        Quantity      INT               NOT NULL,
        UnitPrice     DECIMAL(18,2)     NOT NULL,   -- precio al momento de la compra
        CONSTRAINT PK_OrderDetail         PRIMARY KEY (OrderDetailId),
        CONSTRAINT FK_OrderDetail_Order   FOREIGN KEY (OrderId)   REFERENCES dbo.[Order](OrderId),
        CONSTRAINT FK_OrderDetail_Product FOREIGN KEY (ProductId) REFERENCES dbo.[Product](ProductId)
    );

    CREATE INDEX IX_OrderDetail_OrderId   ON dbo.[OrderDetail](OrderId);
    CREATE INDEX IX_OrderDetail_ProductId ON dbo.[OrderDetail](ProductId);
END;
GO

/* ---------------------------------------------------------------
   Categorías iniciales (solo si la tabla está vacía)
   --------------------------------------------------------------- */
IF NOT EXISTS (SELECT 1 FROM dbo.[Category])
BEGIN
    INSERT INTO dbo.[Category] (Icon, Name) VALUES
        (N'kebab_dining', N'Chorizos'),
        (N'set_meal',     N'Pavos'),
        (N'restaurant',   N'Perniles'),
        (N'lunch_dining', N'Muchachos rellenos');
END;
GO

SELECT CategoryId, Icon, Name FROM dbo.[Category];
GO
