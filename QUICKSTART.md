# ?? Inicio Rápido - TiendaRopa API

## ? Opción 1: Local (5 minutos)

### Requisitos
- .NET 8.0 SDK
- SQL Server LocalDB o Express

### Pasos

1. **Configurar Base de Datos**
```bash
# Ejecutar en SQL Server Management Studio o sqlcmd
sqlcmd -S (localdb)\mssqllocaldb -i Database\CreateDatabase.sql
```

2. **Configurar appsettings.Development.json**
```json
{
  "KeyVault": { "Uri": "" },
  "SqlDatabase": {
    "ConnectionString": "Server=(localdb)\\mssqllocaldb;Database=TiendaRopaDb;Trusted_Connection=True;TrustServerCertificate=True;"
  },
  "ServiceBus": {
    "ConnectionString": "Endpoint=sb://localhost;SharedAccessKeyName=test;SharedAccessKey=test",
    "QueueName": "productos-queue"
  }
}
```

3. **Ejecutar**
```bash
dotnet run
```

4. **Probar**
Abrir: `https://localhost:5001/swagger`

## ?? Opción 2: Azure (15 minutos)

### Requisitos
- Azure Subscription
- Azure CLI instalado y autenticado

### Pasos

1. **Login en Azure**
```bash
az login
```

2. **Ejecutar Script de Setup**
```powershell
cd Scripts
.\Setup-AzureResources.ps1 `
  -ResourceGroupName "rg-tiendaropa" `
  -SqlAdminPassword "TuPassword123!" `
  -Environment "dev"
```

3. **Ejecutar Script SQL**
Conectarse a Azure SQL y ejecutar `Database\AzureSqlSetup.sql`

4. **Actualizar appsettings.Development.json**
```json
{
  "KeyVault": {
    "Uri": "https://kv-tiendaropa-dev.vault.azure.net/"
  }
}
```

5. **Ejecutar**
```bash
dotnet run
```

## ?? Probar la API

### Con Swagger UI
1. Ir a `https://localhost:5001/swagger`
2. Expandir endpoints
3. Click en "Try it out"
4. Ejecutar

### Con curl

```bash
# Obtener todos los productos
curl https://localhost:5001/api/productos

# Obtener un producto
curl https://localhost:5001/api/productos/1

# Crear un producto
curl -X POST https://localhost:5001/api/productos \
  -H "Content-Type: application/json" \
  -d '{
    "nombre": "Producto Test",
    "descripcion": "Descripción test",
    "precio": 29.99,
    "stock": 100,
    "categoria": "Test"
  }'

# Actualizar un producto
curl -X PUT https://localhost:5001/api/productos/1 \
  -H "Content-Type: application/json" \
  -d '{
    "precio": 34.99,
    "stock": 95
  }'

# Eliminar un producto
curl -X DELETE https://localhost:5001/api/productos/1
```

### Con Postman
1. Importar `Postman\TiendaRopaAPI.postman_collection.json`
2. Actualizar variable `baseUrl` si es necesario
3. Ejecutar requests

## ?? Verificar Service Bus (Azure)

```bash
# Ver mensajes en la cola
az servicebus queue show \
  --resource-group rg-tiendaropa \
  --namespace-name sb-tiendaropa-dev \
  --name productos-queue
```

## ??? Consultar Base de Datos

```sql
-- Ver todos los productos
SELECT * FROM Productos;

-- Ver resumen por categoría
SELECT * FROM vw_ResumenPorCategoria;

-- Ver productos con bajo stock
SELECT * FROM vw_ProductosBajoStock;

-- Ejecutar SP
EXEC sp_GetProductosActivos;
EXEC sp_GetProductosPorCategoria @Categoria = 'Camisetas';
```

## ?? Solución de Problemas

### Error: Cannot connect to SQL Server
```bash
# Verificar que SQL Server esté ejecutándose
services.msc  # Buscar "SQL Server"
```

### Error: Access denied to Key Vault
```bash
# Verificar login en Azure
az account show

# Si no estás logueado
az login
```

### Service Bus no envía mensajes
- Para desarrollo local, el Service Bus solo registra en logs
- Verifica los logs en la consola: busca "MOCK: Mensaje Service Bus"

### La API no inicia
```bash
# Limpiar y reconstruir
dotnet clean
dotnet build
dotnet run
```

## ?? Siguiente Lectura

- **Configuración completa**: Ver `README.md`
- **Setup local sin Azure**: Ver `SETUP_LOCAL.md`
- **Mejores prácticas**: Ver `BEST_PRACTICES.md`
- **Resumen del proyecto**: Ver `RESUMEN.md`

## ?? ¡Listo!

Tu API está funcionando. Ahora puedes:
- ? Crear, consultar, actualizar y eliminar productos
- ? Ver mensajes en Service Bus (en Azure)
- ? Los secretos están protegidos en Key Vault (en Azure)
- ? Todo está documentado en Swagger

---

**¿Necesitas ayuda?** Revisa los archivos de documentación o los logs de la aplicación.
