-- ================================================
-- Script de creación de base de datos
-- TiendaRopa API - Azure SQL Database
-- ================================================

-- Crear la base de datos (si no existe)
IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = 'TiendaRopaDb')
BEGIN
    CREATE DATABASE TiendaRopaDb;
END
GO

USE TiendaRopaDb;
GO

-- ================================================
-- Tabla: Productos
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
        
        CONSTRAINT [PK_Productos] PRIMARY KEY CLUSTERED ([Id] ASC)
    );

    -- Crear índices para mejorar el rendimiento
    CREATE NONCLUSTERED INDEX [IX_Productos_Nombre] 
        ON [dbo].[Productos]([Nombre] ASC);
    
    CREATE NONCLUSTERED INDEX [IX_Productos_Categoria] 
        ON [dbo].[Productos]([Categoria] ASC);
    
    CREATE NONCLUSTERED INDEX [IX_Productos_Activo] 
        ON [dbo].[Productos]([Activo] ASC);

    PRINT 'Tabla Productos creada exitosamente';
END
ELSE
BEGIN
    PRINT 'La tabla Productos ya existe';
END
GO

-- ================================================
-- Insertar datos de prueba
-- ================================================
IF NOT EXISTS (SELECT TOP 1 1 FROM [dbo].[Productos])
BEGIN
    INSERT INTO [dbo].[Productos] ([Nombre], [Descripcion], [Precio], [Stock], [Categoria], [FechaCreacion], [Activo])
    VALUES 
        (N'Camiseta Básica', N'Camiseta de algodón 100% en diversos colores', 15.99, 100, N'Camisetas', GETUTCDATE(), 1),
        (N'Pantalón Vaquero', N'Pantalón denim clásico de corte recto', 45.99, 50, N'Pantalones', GETUTCDATE(), 1),
        (N'Chaqueta Deportiva', N'Chaqueta ligera para actividades al aire libre', 79.99, 30, N'Chaquetas', GETUTCDATE(), 1),
        (N'Vestido Floral', N'Vestido de verano con estampado floral', 55.50, 25, N'Vestidos', GETUTCDATE(), 1),
        (N'Zapatillas Running', N'Zapatillas deportivas para correr', 89.99, 40, N'Calzado', GETUTCDATE(), 1),
        (N'Bufanda de Lana', N'Bufanda cálida para invierno', 22.50, 60, N'Accesorios', GETUTCDATE(), 1),
        (N'Jersey de Punto', N'Jersey tejido a mano con lana merino', 65.00, 35, N'Jerseys', GETUTCDATE(), 1),
        (N'Falda Midi', N'Falda elegante de longitud media', 39.99, 45, N'Faldas', GETUTCDATE(), 1),
        (N'Abrigo de Invierno', N'Abrigo largo con capucha', 129.99, 20, N'Abrigos', GETUTCDATE(), 1),
        (N'Sandalias de Playa', N'Sandalias cómodas para verano', 25.99, 80, N'Calzado', GETUTCDATE(), 1);

    PRINT 'Datos de prueba insertados exitosamente';
END
ELSE
BEGIN
    PRINT 'Ya existen datos en la tabla Productos';
END
GO

-- ================================================
-- Stored Procedure: Obtener productos activos
-- ================================================
IF EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[sp_GetProductosActivos]') AND type in (N'P', N'PC'))
    DROP PROCEDURE [dbo].[sp_GetProductosActivos];
GO

CREATE PROCEDURE [dbo].[sp_GetProductosActivos]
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

-- ================================================
-- Stored Procedure: Obtener productos por categoría
-- ================================================
IF EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[sp_GetProductosPorCategoria]') AND type in (N'P', N'PC'))
    DROP PROCEDURE [dbo].[sp_GetProductosPorCategoria];
GO

CREATE PROCEDURE [dbo].[sp_GetProductosPorCategoria]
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

-- ================================================
-- Stored Procedure: Actualizar stock de producto
-- ================================================
IF EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[sp_ActualizarStock]') AND type in (N'P', N'PC'))
    DROP PROCEDURE [dbo].[sp_ActualizarStock];
GO

CREATE PROCEDURE [dbo].[sp_ActualizarStock]
    @ProductoId INT,
    @CantidadCambio INT
AS
BEGIN
    SET NOCOUNT ON;
    
    BEGIN TRY
        BEGIN TRANSACTION;
        
        UPDATE [dbo].[Productos]
        SET Stock = Stock + @CantidadCambio,
            FechaActualizacion = GETUTCDATE()
        WHERE Id = @ProductoId;
        
        IF @@ROWCOUNT = 0
        BEGIN
            THROW 50001, 'Producto no encontrado', 1;
        END
        
        COMMIT TRANSACTION;
        
        SELECT 'Stock actualizado correctamente' AS Mensaje;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;
        
        THROW;
    END CATCH
END
GO

-- ================================================
-- Vista: Resumen de productos por categoría
-- ================================================
IF EXISTS (SELECT * FROM sys.views WHERE object_id = OBJECT_ID(N'[dbo].[vw_ResumenPorCategoria]'))
    DROP VIEW [dbo].[vw_ResumenPorCategoria];
GO

CREATE VIEW [dbo].[vw_ResumenPorCategoria]
AS
    SELECT 
        Categoria,
        COUNT(*) AS TotalProductos,
        SUM(Stock) AS StockTotal,
        AVG(Precio) AS PrecioPromedio,
        MIN(Precio) AS PrecioMinimo,
        MAX(Precio) AS PrecioMaximo
    FROM [dbo].[Productos]
    WHERE Activo = 1
    GROUP BY Categoria;
GO

PRINT 'Script ejecutado correctamente';
PRINT 'Base de datos TiendaRopaDb configurada';
GO
