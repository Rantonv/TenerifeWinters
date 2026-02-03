-- ================================================
-- Script de configuración para Azure SQL Database
-- TiendaRopa API
-- ================================================

-- IMPORTANTE: Este script debe ejecutarse en Azure SQL Database
-- Las instrucciones de creación de base de datos y USE no son necesarias en Azure SQL

-- ================================================
-- Crear tabla Productos
-- ================================================
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Productos]') AND type in (N'U'))
BEGIN
    CREATE TABLE [dbo].[Productos] (
        [Id] INT IDENTITY(1,1) NOT NULL,
        [Nombre] NVARCHAR(200) NOT NULL,
        [Descripcion] NVARCHAR(1000) NULL,
        [Precio] DECIMAL(18,2) NOT NULL,
        [Stock] INT NOT NULL DEFAULT 0,
        [Categoria] NVARCHAR(100) NULL,
        [FechaCreacion] DATETIME2(7) NOT NULL DEFAULT GETUTCDATE(),
        [FechaActualizacion] DATETIME2(7) NULL,
        [Activo] BIT NOT NULL DEFAULT 1,
        
        CONSTRAINT [PK_Productos] PRIMARY KEY CLUSTERED ([Id] ASC) WITH (STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF)
    ) ON [PRIMARY];
END
GO

-- ================================================
-- Crear tabla Pedidos
-- ================================================
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Pedidos]') AND type in (N'U'))
BEGIN
    CREATE TABLE [dbo].[Pedidos] (
        [Id] INT IDENTITY(1,1) NOT NULL,
        [ClienteNombre] NVARCHAR(200) NOT NULL,
        [ClienteEmail] NVARCHAR(200) NOT NULL,
        [Total] DECIMAL(18,2) NOT NULL,
        [Estado] NVARCHAR(50) NOT NULL DEFAULT 'Pendiente',
        [FechaCreacion] DATETIME2(7) NOT NULL DEFAULT GETUTCDATE(),
        [FechaActualizacion] DATETIME2(7) NULL,
        
        CONSTRAINT [PK_Pedidos] PRIMARY KEY CLUSTERED ([Id] ASC)
    ) ON [PRIMARY];
END
GO

-- ================================================
-- Crear tabla DetallesPedido
-- ================================================
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[DetallesPedido]') AND type in (N'U'))
BEGIN
    CREATE TABLE [dbo].[DetallesPedido] (
        [Id] INT IDENTITY(1,1) NOT NULL,
        [PedidoId] INT NOT NULL,
        [ProductoId] INT NOT NULL,
        [ProductoNombre] NVARCHAR(200) NOT NULL,
        [Cantidad] INT NOT NULL,
        [PrecioUnitario] DECIMAL(18,2) NOT NULL,
        [Subtotal] DECIMAL(18,2) NOT NULL,
        
        CONSTRAINT [PK_DetallesPedido] PRIMARY KEY CLUSTERED ([Id] ASC),
        CONSTRAINT [FK_DetallesPedido_Pedidos] FOREIGN KEY ([PedidoId]) REFERENCES [dbo].[Pedidos]([Id]),
        CONSTRAINT [FK_DetallesPedido_Productos] FOREIGN KEY ([ProductoId]) REFERENCES [dbo].[Productos]([Id])
    ) ON [PRIMARY];
END
GO

-- ================================================
-- Crear índices
-- ================================================
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Productos_Nombre')
    CREATE NONCLUSTERED INDEX [IX_Productos_Nombre] ON [dbo].[Productos]([Nombre] ASC);
GO

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Productos_Categoria')
    CREATE NONCLUSTERED INDEX [IX_Productos_Categoria] ON [dbo].[Productos]([Categoria] ASC);
GO

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Productos_Activo')
    CREATE NONCLUSTERED INDEX [IX_Productos_Activo] ON [dbo].[Productos]([Activo] ASC) INCLUDE ([Nombre], [Precio], [Stock]);
GO

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Pedidos_Estado')
    CREATE NONCLUSTERED INDEX [IX_Pedidos_Estado] ON [dbo].[Pedidos]([Estado] ASC);
GO

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_Pedidos_ClienteEmail')
    CREATE NONCLUSTERED INDEX [IX_Pedidos_ClienteEmail] ON [dbo].[Pedidos]([ClienteEmail] ASC);
GO

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_DetallesPedido_PedidoId')
    CREATE NONCLUSTERED INDEX [IX_DetallesPedido_PedidoId] ON [dbo].[DetallesPedido]([PedidoId] ASC);
GO

-- ================================================
-- Datos iniciales de prueba
-- ================================================
IF NOT EXISTS (SELECT TOP 1 1 FROM [dbo].[Productos])
BEGIN
    SET IDENTITY_INSERT [dbo].[Productos] OFF;
    
    INSERT INTO [dbo].[Productos] ([Nombre], [Descripcion], [Precio], [Stock], [Categoria], [FechaCreacion], [Activo])
    VALUES 
        (N'Camiseta Básica Blanca', N'Camiseta de algodón 100% transpirable en color blanco', 15.99, 100, N'Camisetas', GETUTCDATE(), 1),
        (N'Pantalón Vaquero Azul', N'Pantalón denim clásico de corte recto, ajuste cómodo', 45.99, 50, N'Pantalones', GETUTCDATE(), 1),
        (N'Chaqueta Deportiva Negra', N'Chaqueta ligera resistente al viento para actividades deportivas', 79.99, 30, N'Chaquetas', GETUTCDATE(), 1),
        (N'Vestido Floral Verano', N'Vestido ligero de verano con estampado floral colorido', 55.50, 25, N'Vestidos', GETUTCDATE(), 1),
        (N'Zapatillas Running Pro', N'Zapatillas deportivas profesionales con amortiguación avanzada', 89.99, 40, N'Calzado', GETUTCDATE(), 1),
        (N'Bufanda de Lana Merino', N'Bufanda cálida de lana merino para invierno', 22.50, 60, N'Accesorios', GETUTCDATE(), 1),
        (N'Jersey de Punto Gris', N'Jersey tejido con lana merino de alta calidad', 65.00, 35, N'Jerseys', GETUTCDATE(), 1),
        (N'Falda Midi Elegante', N'Falda elegante de longitud media para ocasiones especiales', 39.99, 45, N'Faldas', GETUTCDATE(), 1),
        (N'Abrigo de Invierno Negro', N'Abrigo largo con capucha y forro térmico', 129.99, 20, N'Abrigos', GETUTCDATE(), 1),
        (N'Sandalias Playa Cómodas', N'Sandalias ligeras y cómodas perfectas para verano', 25.99, 80, N'Calzado', GETUTCDATE(), 1),
        (N'Polo Deportivo', N'Polo de tejido técnico con secado rápido', 29.99, 70, N'Camisetas', GETUTCDATE(), 1),
        (N'Shorts Cargo', N'Shorts cargo con múltiples bolsillos', 34.99, 55, N'Pantalones', GETUTCDATE(), 1),
        (N'Blusa Elegante', N'Blusa de seda con diseño sofisticado', 49.99, 40, N'Blusas', GETUTCDATE(), 1),
        (N'Gorra Deportiva', N'Gorra ajustable con protección UV', 18.99, 90, N'Accesorios', GETUTCDATE(), 1),
        (N'Leggings Deportivos', N'Leggings elásticos de alto rendimiento', 32.99, 65, N'Pantalones', GETUTCDATE(), 1);
END
GO

-- ================================================
-- Procedimientos almacenados - Productos
-- ================================================

-- sp_GetProductosActivos
IF OBJECT_ID('dbo.sp_GetProductosActivos', 'P') IS NOT NULL
    DROP PROCEDURE dbo.sp_GetProductosActivos;
GO

CREATE PROCEDURE dbo.sp_GetProductosActivos
AS
BEGIN
    SET NOCOUNT ON;
    
    SELECT 
        Id,
        Nombre,
        Descripcion,
        Precio,
        Stock,
        Categoria,
        FechaCreacion,
        FechaActualizacion,
        Activo
    FROM [dbo].[Productos]
    WHERE Activo = 1
    ORDER BY Nombre;
END
GO

-- sp_GetProductosPorCategoria
IF OBJECT_ID('dbo.sp_GetProductosPorCategoria', 'P') IS NOT NULL
    DROP PROCEDURE dbo.sp_GetProductosPorCategoria;
GO

CREATE PROCEDURE dbo.sp_GetProductosPorCategoria
    @Categoria NVARCHAR(100)
AS
BEGIN
    SET NOCOUNT ON;
    
    SELECT 
        Id,
        Nombre,
        Descripcion,
        Precio,
        Stock,
        Categoria,
        FechaCreacion,
        FechaActualizacion,
        Activo
    FROM [dbo].[Productos]
    WHERE Activo = 1 AND Categoria = @Categoria
    ORDER BY Nombre;
END
GO

-- sp_ActualizarStock
IF OBJECT_ID('dbo.sp_ActualizarStock', 'P') IS NOT NULL
    DROP PROCEDURE dbo.sp_ActualizarStock;
GO

CREATE PROCEDURE dbo.sp_ActualizarStock
    @ProductoId INT,
    @CantidadCambio INT,
    @UsuarioModificacion NVARCHAR(100) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    
    DECLARE @StockActual INT;
    DECLARE @StockNuevo INT;
    
    BEGIN TRY
        BEGIN TRANSACTION;
        
        -- Obtener stock actual
        SELECT @StockActual = Stock
        FROM [dbo].[Productos]
        WHERE Id = @ProductoId;
        
        IF @StockActual IS NULL
        BEGIN
            THROW 50001, 'Producto no encontrado', 1;
        END
        
        SET @StockNuevo = @StockActual + @CantidadCambio;
        
        -- Validar que el stock no sea negativo
        IF @StockNuevo < 0
        BEGIN
            THROW 50002, 'Stock insuficiente para realizar la operación', 1;
        END
        
        -- Actualizar stock
        UPDATE [dbo].[Productos]
        SET Stock = @StockNuevo,
            FechaActualizacion = GETUTCDATE()
        WHERE Id = @ProductoId;
        
        COMMIT TRANSACTION;
        
        SELECT 
            @ProductoId AS ProductoId,
            @StockActual AS StockAnterior,
            @StockNuevo AS StockNuevo,
            'Stock actualizado correctamente' AS Mensaje;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;
        
        DECLARE @ErrorMessage NVARCHAR(4000) = ERROR_MESSAGE();
        DECLARE @ErrorSeverity INT = ERROR_SEVERITY();
        DECLARE @ErrorState INT = ERROR_STATE();
        
        RAISERROR(@ErrorMessage, @ErrorSeverity, @ErrorState);
    END CATCH
END
GO

-- sp_GetEstadisticasProductos
IF OBJECT_ID('dbo.sp_GetEstadisticasProductos', 'P') IS NOT NULL
    DROP PROCEDURE dbo.sp_GetEstadisticasProductos;
GO

CREATE PROCEDURE dbo.sp_GetEstadisticasProductos
AS
BEGIN
    SET NOCOUNT ON;
    
    SELECT 
        COUNT(*) AS TotalProductos,
        COUNT(CASE WHEN Activo = 1 THEN 1 END) AS ProductosActivos,
        COUNT(CASE WHEN Activo = 0 THEN 1 END) AS ProductosInactivos,
        SUM(Stock) AS StockTotal,
        AVG(Precio) AS PrecioPromedio,
        MIN(Precio) AS PrecioMinimo,
        MAX(Precio) AS PrecioMaximo,
        COUNT(DISTINCT Categoria) AS TotalCategorias
    FROM [dbo].[Productos];
END
GO

-- ================================================
-- Procedimientos almacenados - Pedidos
-- ================================================

-- sp_CrearPedido
IF OBJECT_ID('dbo.sp_CrearPedido', 'P') IS NOT NULL
    DROP PROCEDURE dbo.sp_CrearPedido;
GO

CREATE PROCEDURE dbo.sp_CrearPedido
    @ClienteNombre NVARCHAR(200),
    @ClienteEmail NVARCHAR(200),
    @Detalles NVARCHAR(MAX), -- JSON con productos y cantidades
    @PedidoId INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    
    DECLARE @Total DECIMAL(18,2) = 0;
    
    BEGIN TRY
        BEGIN TRANSACTION;
        
        -- Crear pedido
        INSERT INTO [dbo].[Pedidos] (ClienteNombre, ClienteEmail, Total, Estado, FechaCreacion)
        VALUES (@ClienteNombre, @ClienteEmail, 0, 'Pendiente', GETUTCDATE());
        
        SET @PedidoId = SCOPE_IDENTITY();
        
        -- Procesar detalles del pedido
        INSERT INTO [dbo].[DetallesPedido] (PedidoId, ProductoId, ProductoNombre, Cantidad, PrecioUnitario, Subtotal)
        SELECT 
            @PedidoId,
            p.Id,
            p.Nombre,
            JSON_VALUE(value, '$.Cantidad'),
            p.Precio,
            p.Precio * CAST(JSON_VALUE(value, '$.Cantidad') AS INT)
        FROM OPENJSON(@Detalles) 
        CROSS APPLY (
            SELECT * FROM [dbo].[Productos] 
            WHERE Id = CAST(JSON_VALUE(value, '$.ProductoId') AS INT)
        ) p;
        
        -- Calcular total
        SELECT @Total = SUM(Subtotal)
        FROM [dbo].[DetallesPedido]
        WHERE PedidoId = @PedidoId;
        
        -- Actualizar total del pedido
        UPDATE [dbo].[Pedidos]
        SET Total = @Total
        WHERE Id = @PedidoId;
        
        -- Reducir stock
        UPDATE p
        SET p.Stock = p.Stock - d.Cantidad,
            p.FechaActualizacion = GETUTCDATE()
        FROM [dbo].[Productos] p
        INNER JOIN [dbo].[DetallesPedido] d ON p.Id = d.ProductoId
        WHERE d.PedidoId = @PedidoId;
        
        COMMIT TRANSACTION;
        
        SELECT 
            @PedidoId AS PedidoId,
            @Total AS Total,
            'Pedido creado correctamente' AS Mensaje;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;
        
        THROW;
    END CATCH
END
GO

-- sp_GetPedidoPorId
IF OBJECT_ID('dbo.sp_GetPedidoPorId', 'P') IS NOT NULL
    DROP PROCEDURE dbo.sp_GetPedidoPorId;
GO

CREATE PROCEDURE dbo.sp_GetPedidoPorId
    @PedidoId INT
AS
BEGIN
    SET NOCOUNT ON;
    
    -- Pedido
    SELECT 
        Id,
        ClienteNombre,
        ClienteEmail,
        Total,
        Estado,
        FechaCreacion,
        FechaActualizacion
    FROM [dbo].[Pedidos]
    WHERE Id = @PedidoId;
    
    -- Detalles
    SELECT 
        Id,
        PedidoId,
        ProductoId,
        ProductoNombre,
        Cantidad,
        PrecioUnitario,
        Subtotal
    FROM [dbo].[DetallesPedido]
    WHERE PedidoId = @PedidoId;
END
GO

-- ================================================
-- Vistas
-- ================================================

-- vw_ResumenPorCategoria
IF OBJECT_ID('dbo.vw_ResumenPorCategoria', 'V') IS NOT NULL
    DROP VIEW dbo.vw_ResumenPorCategoria;
GO

CREATE VIEW dbo.vw_ResumenPorCategoria
AS
    SELECT 
        ISNULL(Categoria, 'Sin Categoría') AS Categoria,
        COUNT(*) AS TotalProductos,
        SUM(Stock) AS StockTotal,
        AVG(Precio) AS PrecioPromedio,
        MIN(Precio) AS PrecioMinimo,
        MAX(Precio) AS PrecioMaximo,
        SUM(Precio * Stock) AS ValorInventario
    FROM [dbo].[Productos]
    WHERE Activo = 1
    GROUP BY Categoria;
GO

-- vw_ProductosBajoStock
IF OBJECT_ID('dbo.vw_ProductosBajoStock', 'V') IS NOT NULL
    DROP VIEW dbo.vw_ProductosBajoStock;
GO

CREATE VIEW dbo.vw_ProductosBajoStock
AS
    SELECT 
        Id,
        Nombre,
        Descripcion,
        Precio,
        Stock,
        Categoria,
        FechaCreacion,
        FechaActualizacion
    FROM [dbo].[Productos]
    WHERE Activo = 1 AND Stock <= 20;
GO

-- vw_PedidosConDetalles
IF OBJECT_ID('dbo.vw_PedidosConDetalles', 'V') IS NOT NULL
    DROP VIEW dbo.vw_PedidosConDetalles;
GO

CREATE VIEW dbo.vw_PedidosConDetalles
AS
    SELECT 
        p.Id AS PedidoId,
        p.ClienteNombre,
        p.ClienteEmail,
        p.Total,
        p.Estado,
        p.FechaCreacion,
        COUNT(d.Id) AS TotalItems,
        SUM(d.Cantidad) AS TotalUnidades
    FROM [dbo].[Pedidos] p
    LEFT JOIN [dbo].[DetallesPedido] d ON p.Id = d.PedidoId
    GROUP BY p.Id, p.ClienteNombre, p.ClienteEmail, p.Total, p.Estado, p.FechaCreacion;
GO

PRINT '=================================================';
PRINT 'Azure SQL Database configurada correctamente';
PRINT 'Tablas: Productos, Pedidos, DetallesPedido';
PRINT 'Procedimientos: sp_GetProductosActivos, sp_GetProductosPorCategoria, sp_ActualizarStock, sp_GetEstadisticasProductos, sp_CrearPedido, sp_GetPedidoPorId';
PRINT 'Vistas: vw_ResumenPorCategoria, vw_ProductosBajoStock, vw_PedidosConDetalles';
PRINT '=================================================';
GO
