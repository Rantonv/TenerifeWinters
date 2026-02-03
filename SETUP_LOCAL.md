# TiendaRopa API - Guía de Configuración Local

## Configuración para Desarrollo Local (sin Azure)

Si quieres ejecutar el proyecto localmente sin usar Azure, sigue estos pasos:

### 1. Base de Datos Local

Puedes usar SQL Server LocalDB o SQL Server Express:

**Opción A: SQL Server LocalDB**
```json
{
  "SqlDatabase": {
    "ConnectionString": "Server=(localdb)\\mssqllocaldb;Database=TiendaRopaDb;Trusted_Connection=True;TrustServerCertificate=True;"
  }
}
```

**Opción B: SQL Server Express**
```json
{
  "SqlDatabase": {
    "ConnectionString": "Server=localhost\\SQLEXPRESS;Database=TiendaRopaDb;Trusted_Connection=True;TrustServerCertificate=True;"
  }
}
```

Luego ejecuta el script `Database/CreateDatabase.sql` en tu SQL Server local.

### 2. Service Bus Local (Emulador)

Para desarrollo local, puedes:

**Opción A: Usar Azure Service Bus Emulator (cuando esté disponible)**

**Opción B: Modificar el código para no usar Service Bus en desarrollo**

Crea un `ServiceBusServiceMock.cs`:

```csharp
using TiendaRopaApi.Services;

namespace TiendaRopaApi.Services.Mocks;

public class ServiceBusServiceMock : IServiceBusService
{
    private readonly ILogger<ServiceBusServiceMock> _logger;

    public ServiceBusServiceMock(ILogger<ServiceBusServiceMock> logger)
    {
        _logger = logger;
    }

    public Task SendMessageAsync(string messageBody, string operationType)
    {
        _logger.LogInformation("MOCK: Mensaje Service Bus - Operación: {OperationType}, Data: {MessageBody}", 
            operationType, messageBody);
        return Task.CompletedTask;
    }
}
```

Y en `Program.cs` (solo para desarrollo):

```csharp
if (builder.Environment.IsDevelopment())
{
    builder.Services.AddScoped<IServiceBusService, ServiceBusServiceMock>();
}
else
{
    builder.Services.AddScoped<IServiceBusService, ServiceBusService>();
}
```

**Opción C: Usar Azure Service Bus en desarrollo**

Crea un namespace de Service Bus gratuito en Azure y usa las credenciales reales en tu `appsettings.Development.json`.

### 3. Key Vault Local

Para desarrollo local, no uses Key Vault. Mantén los valores en `appsettings.Development.json`:

```json
{
  "KeyVault": {
    "Uri": ""  // Dejar vacío deshabilitará Key Vault
  }
}
```

Actualiza `Program.cs` para que solo cargue Key Vault si la URI está configurada (ya está implementado).

### 4. appsettings.Development.json Completo

```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning",
      "Microsoft.EntityFrameworkCore": "Information"
    }
  },
  "KeyVault": {
    "Uri": ""
  },
  "SqlDatabase": {
    "ConnectionString": "Server=(localdb)\\mssqllocaldb;Database=TiendaRopaDb;Trusted_Connection=True;TrustServerCertificate=True;"
  },
  "ServiceBus": {
    "ConnectionString": "Endpoint=sb://localhost;SharedAccessKeyName=test;SharedAccessKey=test",
    "QueueName": "productos-queue"
  }
}
```

### 5. Ejecutar Migraciones (Alternativa)

Si prefieres usar migraciones de Entity Framework en lugar de scripts SQL:

```bash
# Instalar herramientas EF
dotnet tool install --global dotnet-ef

# Crear migración
dotnet ef migrations add InitialCreate

# Actualizar base de datos
dotnet ef database update
```

### 6. Ejecutar la Aplicación

```bash
dotnet run
```

Acceder a: `https://localhost:5001/swagger`

## Configuración Docker (Opcional)

Para usar contenedores locales:

### docker-compose.yml

```yaml
version: '3.8'

services:
  sqlserver:
    image: mcr.microsoft.com/mssql/server:2022-latest
    environment:
      - ACCEPT_EULA=Y
      - SA_PASSWORD=YourStrong@Passw0rd
    ports:
      - "1433:1433"
    volumes:
      - sqldata:/var/opt/mssql

  api:
    build: .
    ports:
      - "5000:8080"
    environment:
      - ASPNETCORE_ENVIRONMENT=Development
      - SqlDatabase__ConnectionString=Server=sqlserver;Database=TiendaRopaDb;User Id=sa;Password=YourStrong@Passw0rd;TrustServerCertificate=True;
    depends_on:
      - sqlserver

volumes:
  sqldata:
```

Ejecutar:
```bash
docker-compose up
```

## Troubleshooting

### Error: Cannot open server

Si obtienes error de conexión a SQL Server:

1. Verifica que SQL Server esté ejecutándose
2. Verifica el nombre de la instancia
3. Habilita TCP/IP en SQL Server Configuration Manager

### Error: Login failed

Verifica las credenciales en la cadena de conexión.

### Service Bus no funciona localmente

Usa la implementación mock o configura Service Bus en Azure (tier gratuito disponible).
