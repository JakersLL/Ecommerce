/* =====================================================================
   02_contra_entrega.sql
   Proyecto: Ecommerce (Mi Tienda)  |  Base de datos: EcommerceDB

   Agrega a [Order] los datos del pago contra entrega (CA-13):
     PaymentMethod, Status, DeliveryName, DeliveryPhone,
     DeliveryAddress, Notes

   - Idempotente: puedes ejecutarlo varias veces.
   - No borra datos. Las órdenes existentes quedan como
     PaymentMethod = 'ContraEntrega', Status = 'Pendiente' y sin
     datos de entrega (NULL), porque se hicieron antes de este paso.
   ===================================================================== */

USE [EcommerceDB];
GO

IF COL_LENGTH(N'dbo.[Order]', N'PaymentMethod') IS NULL
    ALTER TABLE dbo.[Order] ADD PaymentMethod NVARCHAR(30) NOT NULL
        CONSTRAINT DF_Order_PaymentMethod DEFAULT (N'ContraEntrega');

IF COL_LENGTH(N'dbo.[Order]', N'Status') IS NULL
    ALTER TABLE dbo.[Order] ADD Status NVARCHAR(30) NOT NULL
        CONSTRAINT DF_Order_Status DEFAULT (N'Pendiente');

IF COL_LENGTH(N'dbo.[Order]', N'DeliveryName') IS NULL
    ALTER TABLE dbo.[Order] ADD DeliveryName NVARCHAR(150) NULL;

IF COL_LENGTH(N'dbo.[Order]', N'DeliveryPhone') IS NULL
    ALTER TABLE dbo.[Order] ADD DeliveryPhone NVARCHAR(30) NULL;

IF COL_LENGTH(N'dbo.[Order]', N'DeliveryAddress') IS NULL
    ALTER TABLE dbo.[Order] ADD DeliveryAddress NVARCHAR(250) NULL;

IF COL_LENGTH(N'dbo.[Order]', N'Notes') IS NULL
    ALTER TABLE dbo.[Order] ADD Notes NVARCHAR(500) NULL;
GO

-- Verificación
SELECT OrderId, totalAmount, PaymentMethod, Status, DeliveryName, DeliveryAddress
FROM dbo.[Order];
GO
