# TiendaRopa API - Documentación

API REST para gestión de productos con integración completa de servicios Azure (Azure SQL Database, Key Vault y Service Bus).

## ??? Arquitectura

- **Framework**: .NET 8.0
- **Base de Datos**: Azure SQL Database
- **Gestión de Secretos**: Azure Key Vault
- **Mensajería**: Azure Service Bus
- **ORM**: Entity Framework Core 8.0

## ?? Requisitos Previos

- .NET 8.0 SDK
- Azure Subscription
- Azure CLI (opcional)
- SQL Server Management Studio o Azure Data Studio (para ejecutar scripts)

## ?? Configuración de Recursos Azure

### 1. Azure SQL Database

```bash
# Crear grupo de recursos
az group create --name rg-tiendaropa --location westeurope

# Crear servidor SQL
az sql server create \
  --name sqlserver-tiendaropa \
  --resource-group rg-tiendaropa \
  --location westeurope \
  --admin-user sqladmin \
  --admin-password "YourPassword123!"

# Crear base de datos
az sql db create \
  --resource-group rg-tiendaropa \
  --server sqlserver-tiendaropa \
  --name TiendaRopaDb \
  --service-objective S0
```

Después de crear la base de datos, ejecuta el script `Database/AzureSqlSetup.sql` para crear las tablas y procedimientos.

### 2. Azure Key Vault

```bash
# Crear Key Vault
az keyvault create \
  --name kv-tiendaropa \
  --resource-group rg-tiendaropa \
  --location westeurope

# Agregar connection string de SQL
az keyvault secret set \
  --vault-name kv-tiendaropa \
  --name SqlDatabase--ConnectionString \
  --value "Server=tcp:sqlserver-tiendaropa.database.windows.net,1433;Database=TiendaRopaDb;User ID=sqladmin;Password=YourPassword123!;Encrypt=True;TrustServerCertificate=False;Connection Timeout=30;"
```

### 3. Azure Service Bus

```bash
# Crear namespace de Service Bus
az servicebus namespace create \
  --name sb-tiendaropa \
  --resource-group rg-tiendaropa \
  --location westeurope \
  --sku Standard

# Crear cola
az servicebus queue create \
  --name productos-queue \
  --namespace-name sb-tiendaropa \
  --resource-group rg-tiendaropa

# Obtener connection string
az servicebus namespace authorization-rule keys list \
  --resource-group rg-tiendaropa \
  --namespace-name sb-tiendaropa \
  --name RootManageSharedAccessKey \
  --query primaryConnectionString \
  --output tsv
```

Agregar el connection string al Key Vault:

```bash
az keyvault secret set \
  --vault-name kv-tiendaropa \
  --name ServiceBus--ConnectionString \
  --value "Endpoint=sb://sb-tiendaropa.servicebus.windows.net/;SharedAccessKeyName=RootManageSharedAccessKey;SharedAccessKey=YOUR_KEY"

az keyvault secret set \
  --vault-name kv-tiendaropa \
  --name ServiceBus--QueueName \
  --value "productos-queue"
```

### 4. Configurar Identidad Administrada (Managed Identity)

Para producción, configura una Managed Identity en tu App Service:

```bash
# Crear App Service Plan
az appservice plan create \
  --name plan-tiendaropa \
  --resource-group rg-tiendaropa \
  --sku B1 \
  --is-linux

# Crear Web App
az webapp create \
  --resource-group rg-tiendaropa \
  --plan plan-tiendaropa \
  --name app-tiendaropa \
  --runtime "DOTNETCORE:8.0"

# Habilitar Managed Identity
az webapp identity assign \
  --name app-tiendaropa \
  --resource-group rg-tiendaropa

# Dar permisos al Key Vault
az keyvault set-policy \
  --name kv-tiendaropa \
  --object-id $(az webapp identity show --name app-tiendaropa --resource-group rg-tiendaropa --query principalId -o tsv) \
  --secret-permissions get list
```

## ?? Configuración Local

### 1. Actualizar appsettings.Development.json

```json
{
  "KeyVault": {
    "Uri": "https://kv-tiendaropa.vault.azure.net/"
  },
  "SqlDatabase": {
    "ConnectionString": "Server=sqlserver-tiendaropa.database.windows.net;Database=TiendaRopaDb;User ID=sqladmin;Password=YourPassword123!;Encrypt=True;"
  },
  "ServiceBus": {
    "ConnectionString": "Endpoint=sb://sb-tiendaropa.servicebus.windows.net/;SharedAccessKeyName=RootManageSharedAccessKey;SharedAccessKey=YOUR_KEY",
    "QueueName": "productos-queue"
  }
}
```

### 2. Autenticación Local

Para desarrollo local, usa Azure CLI:

```bash
az login
```

## ?? Ejecutar el Proyecto

```bash
# Restaurar paquetes
dotnet restore

# Ejecutar la aplicación
dotnet run

# O con watch para desarrollo
dotnet watch run
```

La API estará disponible en: `https://localhost:5001` o `http://localhost:5000`

Swagger UI: `https://localhost:5001/swagger`

## ?? Endpoints API

### Productos

| Método | Endpoint | Descripción |
|--------|----------|-------------|
| GET | `/api/productos` | Obtener todos los productos activos |
| GET | `/api/productos/{id}` | Obtener un producto por ID |
| GET | `/api/productos/categoria/{categoria}` | Obtener productos por categoría |
| POST | `/api/productos` | Crear un nuevo producto |
| PUT | `/api/productos/{id}` | Actualizar un producto |
| DELETE | `/api/productos/{id}` | Eliminar un producto (borrado lógico) |

### Ejemplos de Request

**Crear Producto:**
```json
POST /api/productos
{
  "nombre": "Camiseta Nueva",
  "descripcion": "Camiseta de algodón",
  "precio": 19.99,
  "stock": 50,
  "categoria": "Camisetas"
}
```

**Actualizar Producto:**
```json
PUT /api/productos/1
{
  "precio": 24.99,
  "stock": 45
}
```

## ?? Gestión de Secretos con Key Vault

La aplicación usa Key Vault para gestionar secretos de forma segura:

1. **ConnectionString SQL**: `SqlDatabase--ConnectionString`
2. **ConnectionString Service Bus**: `ServiceBus--ConnectionString`
3. **Nombre de Cola**: `ServiceBus--QueueName`

Los secretos se cargan automáticamente al inicio usando `DefaultAzureCredential`.

## ?? Mensajes Service Bus

Cada operación CRUD envía un mensaje a Service Bus con el formato:

```json
{
  "OperationType": "CREACION_PRODUCTO",
  "Timestamp": "2024-01-26T10:30:00Z",
  "Data": "{ ... producto ... }"
}
```

Tipos de operación:
- `CONSULTA_PRODUCTOS`
- `CONSULTA_PRODUCTO`
- `CONSULTA_POR_CATEGORIA`
- `CREACION_PRODUCTO`
- `ACTUALIZACION_PRODUCTO`
- `ELIMINACION_PRODUCTO`

## ?? Base de Datos

### Scripts Disponibles

1. **CreateDatabase.sql**: Script para SQL Server local
2. **AzureSqlSetup.sql**: Script optimizado para Azure SQL Database

### Características:

- **Tabla Productos**: Con índices optimizados
- **Procedimientos Almacenados**:
  - `sp_GetProductosActivos`
  - `sp_GetProductosPorCategoria`
  - `sp_ActualizarStock`
  - `sp_GetEstadisticasProductos`
- **Vistas**:
  - `vw_ResumenPorCategoria`
  - `vw_ProductosBajoStock`

## ?? Testing

Puedes usar las siguientes herramientas para probar el API:

- **Swagger UI**: `https://localhost:5001/swagger`
- **Postman**: Importa la colección desde Swagger
- **curl**: Ejemplos de comandos

```bash
# Obtener todos los productos
curl -X GET https://localhost:5001/api/productos

# Crear un producto
curl -X POST https://localhost:5001/api/productos \
  -H "Content-Type: application/json" \
  -d '{"nombre":"Producto Test","precio":29.99,"stock":100}'
```

## ?? Monitoreo

Para monitorear el API en Azure:

1. **Application Insights**: Agregar paquete `Microsoft.ApplicationInsights.AspNetCore`
2. **Log Analytics**: Conectar Service Bus y SQL Database
3. **Azure Monitor**: Configurar alertas

## ?? Seguridad

- ? Secretos en Key Vault
- ? Managed Identity para autenticación
- ? HTTPS enforced
- ? SQL Injection prevention (Entity Framework)
- ? CORS configurado

## ?? Notas de Producción

Antes de desplegar a producción:

1. Remover connection strings hardcodeados
2. Configurar Application Insights
3. Implementar rate limiting
4. Agregar validación de datos más robusta
5. Configurar logs estructurados
6. Implementar circuit breaker para Service Bus
7. Configurar backup automático de Azure SQL

## ?? Contribución

Este es un proyecto de ejemplo. Siéntete libre de adaptarlo a tus necesidades.

## ?? Licencia

MIT License
