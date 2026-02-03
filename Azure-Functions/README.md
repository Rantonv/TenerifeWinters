# Azure Functions para Event Processing

## Proyecto: TiendaRopa.Functions

### Instalación

```bash
# Crear proyecto de Functions
dotnet new functionapp --name TiendaRopa.Functions --framework net8.0

# Navegar al proyecto
cd TiendaRopa.Functions

# Agregar paquetes necesarios
dotnet add package Microsoft.Azure.Functions.Worker
dotnet add package Microsoft.Azure.Functions.Worker.Sdk
dotnet add package Microsoft.Azure.Functions.Worker.Extensions.ServiceBus
dotnet add package Azure.Messaging.ServiceBus
dotnet add package Azure.Identity
dotnet add package Microsoft.ApplicationInsights.WorkerService
```

### Estructura

```
TiendaRopa.Functions/
??? ProcessProductEvents.cs      # Procesa eventos de productos
??? ProcessOrderEvents.cs        # Procesa eventos de pedidos
??? SendNotifications.cs         # Envía notificaciones
??? Analytics.cs                 # Procesa analytics en tiempo real
??? host.json
??? local.settings.json
??? Program.cs
```

### Funciones Implementadas

#### 1. ProcessProductEvents
- **Trigger**: Service Bus Queue "productos-queue"
- **Acción**: Procesa cambios en productos
- **Output**: Application Insights / Cosmos DB

#### 2. ProcessOrderEvents
- **Trigger**: Service Bus Topic "pedidos-topic"
- **Acción**: Procesa pedidos creados
- **Output**: Envía a Logic App para notificaciones

#### 3. Analytics
- **Trigger**: Service Bus Subscription
- **Acción**: Calcula métricas en tiempo real
- **Output**: Event Hub / Storage

#### 4. SendNotifications
- **Trigger**: Queue "notificaciones-queue"
- **Acción**: Envía emails/SMS
- **Providers**: SendGrid, Twilio

### Configuración

#### local.settings.json
```json
{
  "IsEncrypted": false,
  "Values": {
    "AzureWebJobsStorage": "UseDevelopmentStorage=true",
    "FUNCTIONS_WORKER_RUNTIME": "dotnet-isolated",
    "ServiceBusConnectionString": "Endpoint=sb://...",
    "ProductosQueue": "productos-queue",
    "PedidosQueue": "pedidos-queue",
    "APPLICATIONINSIGHTS_CONNECTION_STRING": "InstrumentationKey=..."
  }
}
```

### Deploy

```bash
# Publicar
func azure functionapp publish tiendaropa-functions

# O con Azure CLI
az functionapp deployment source config-zip \
  --resource-group rg-tiendaropa \
  --name tiendaropa-functions \
  --src publish.zip
```

## Código de Ejemplo

### ProcessProductEvents.cs

```csharp
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace TiendaRopa.Functions;

public class ProcessProductEvents
{
    private readonly ILogger<ProcessProductEvents> _logger;

    public ProcessProductEvents(ILogger<ProcessProductEvents> logger)
    {
        _logger = logger;
    }

    [Function(nameof(ProcessProductEvents))]
    public async Task Run(
        [ServiceBusTrigger("productos-queue", Connection = "ServiceBusConnectionString")]
        string message)
    {
        _logger.LogInformation("Procesando evento de producto: {Message}", message);

        try
        {
            var evento = JsonSerializer.Deserialize<ProductoEvento>(message);
            
            if (evento == null)
            {
                _logger.LogWarning("No se pudo deserializar el mensaje");
                return;
            }

            // Procesar según el tipo de operación
            switch (evento.OperationType)
            {
                case "CREACION_PRODUCTO":
                    await ProcesarCreacion(evento);
                    break;
                case "ACTUALIZACION_PRODUCTO":
                    await ProcesarActualizacion(evento);
                    break;
                case "ELIMINACION_PRODUCTO":
                    await ProcesarEliminacion(evento);
                    break;
                default:
                    _logger.LogInformation("Tipo de operación: {OpType}", evento.OperationType);
                    break;
            }

            // Enviar métricas a Application Insights
            _logger.LogMetric("ProductoEvento", 1, new Dictionary<string, object>
            {
                { "OperationType", evento.OperationType },
                { "Timestamp", evento.Timestamp }
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error procesando evento de producto");
            throw; // Requeue el mensaje
        }
    }

    private async Task ProcesarCreacion(ProductoEvento evento)
    {
        _logger.LogInformation("Nuevo producto creado: {Data}", evento.Data);
        // Aquí puedes: 
        // - Guardar en Cosmos DB para analytics
        // - Indexar en Azure Search
        // - Enviar a un data lake
        await Task.CompletedTask;
    }

    private async Task ProcesarActualizacion(ProductoEvento evento)
    {
        _logger.LogInformation("Producto actualizado: {Data}", evento.Data);
        // Actualizar caches, search indexes, etc.
        await Task.CompletedTask;
    }

    private async Task ProcesarEliminacion(ProductoEvento evento)
    {
        _logger.LogInformation("Producto eliminado: {Data}", evento.Data);
        // Marcar como eliminado en sistemas externos
        await Task.CompletedTask;
    }
}

public class ProductoEvento
{
    public string OperationType { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
    public string Data { get; set; } = string.Empty;
}
```

### ProcessOrderEvents.cs

```csharp
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using Azure.Messaging.ServiceBus;
using System.Text.Json;

namespace TiendaRopa.Functions;

public class ProcessOrderEvents
{
    private readonly ILogger<ProcessOrderEvents> _logger;
    private readonly ServiceBusClient _serviceBusClient;

    public ProcessOrderEvents(
        ILogger<ProcessOrderEvents> logger,
        ServiceBusClient serviceBusClient)
    {
        _logger = logger;
        _serviceBusClient = serviceBusClient;
    }

    [Function(nameof(ProcessOrderEvents))]
    public async Task Run(
        [ServiceBusTrigger("pedidos-queue", Connection = "ServiceBusConnectionString")]
        string message)
    {
        _logger.LogInformation("Procesando pedido: {Message}", message);

        try
        {
            var pedidoEvento = JsonSerializer.Deserialize<PedidoEvento>(message);
            
            if (pedidoEvento == null)
            {
                _logger.LogWarning("No se pudo deserializar el pedido");
                return;
            }

            // Enviar notificación al cliente
            await EnviarNotificacionCliente(pedidoEvento);

            // Actualizar analytics
            await ActualizarAnalytics(pedidoEvento);

            _logger.LogInformation("Pedido procesado exitosamente: {PedidoId}", 
                pedidoEvento.PedidoId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error procesando pedido");
            throw;
        }
    }

    private async Task EnviarNotificacionCliente(PedidoEvento pedido)
    {
        var sender = _serviceBusClient.CreateSender("notificaciones-queue");
        
        var notificacion = new
        {
            Tipo = "EMAIL",
            Destinatario = pedido.Email,
            Asunto = $"Pedido #{pedido.PedidoId} confirmado",
            Cuerpo = $"Hola {pedido.Cliente}, tu pedido por €{pedido.Total} ha sido confirmado."
        };

        var mensaje = new ServiceBusMessage(JsonSerializer.Serialize(notificacion));
        await sender.SendMessageAsync(mensaje);
        
        _logger.LogInformation("Notificación enviada a {Email}", pedido.Email);
    }

    private async Task ActualizarAnalytics(PedidoEvento pedido)
    {
        // Enviar a Event Hub o Cosmos DB para analytics
        _logger.LogInformation("Actualizando analytics para pedido {PedidoId}", pedido.PedidoId);
        await Task.CompletedTask;
    }
}

public class PedidoEvento
{
    public int PedidoId { get; set; }
    public string Cliente { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public decimal Total { get; set; }
    public int CantidadItems { get; set; }
}
```

### SendNotifications.cs

```csharp
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace TiendaRopa.Functions;

public class SendNotifications
{
    private readonly ILogger<SendNotifications> _logger;
    // Aquí inyectarías SendGridClient, TwilioClient, etc.

    public SendNotifications(ILogger<SendNotifications> logger)
    {
        _logger = logger;
    }

    [Function(nameof(SendNotifications))]
    public async Task Run(
        [ServiceBusTrigger("notificaciones-queue", Connection = "ServiceBusConnectionString")]
        string message)
    {
        _logger.LogInformation("Enviando notificación: {Message}", message);

        try
        {
            var notificacion = JsonSerializer.Deserialize<Notificacion>(message);
            
            if (notificacion == null)
            {
                _logger.LogWarning("No se pudo deserializar la notificación");
                return;
            }

            switch (notificacion.Tipo.ToUpper())
            {
                case "EMAIL":
                    await EnviarEmail(notificacion);
                    break;
                case "SMS":
                    await EnviarSMS(notificacion);
                    break;
                case "PUSH":
                    await EnviarPushNotification(notificacion);
                    break;
                default:
                    _logger.LogWarning("Tipo de notificación desconocido: {Tipo}", notificacion.Tipo);
                    break;
            }

            _logger.LogInformation("Notificación enviada exitosamente");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error enviando notificación");
            throw;
        }
    }

    private async Task EnviarEmail(Notificacion notificacion)
    {
        _logger.LogInformation("Enviando email a {Destinatario}", notificacion.Destinatario);
        // Implementar con SendGrid
        // var client = new SendGridClient(apiKey);
        // var msg = new SendGridMessage { ... };
        // await client.SendEmailAsync(msg);
        await Task.CompletedTask;
    }

    private async Task EnviarSMS(Notificacion notificacion)
    {
        _logger.LogInformation("Enviando SMS a {Destinatario}", notificacion.Destinatario);
        // Implementar con Twilio
        await Task.CompletedTask;
    }

    private async Task EnviarPushNotification(Notificacion notificacion)
    {
        _logger.LogInformation("Enviando push a {Destinatario}", notificacion.Destinatario);
        // Implementar con Azure Notification Hubs
        await Task.CompletedTask;
    }
}

public class Notificacion
{
    public string Tipo { get; set; } = string.Empty;
    public string Destinatario { get; set; } = string.Empty;
    public string Asunto { get; set; } = string.Empty;
    public string Cuerpo { get; set; } = string.Empty;
}
```

### Analytics.cs

```csharp
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace TiendaRopa.Functions;

public class Analytics
{
    private readonly ILogger<Analytics> _logger;

    public Analytics(ILogger<Analytics> logger)
    {
        _logger = logger;
    }

    [Function(nameof(Analytics))]
    public async Task Run(
        [ServiceBusTrigger("productos-queue", Connection = "ServiceBusConnectionString")]
        string message)
    {
        _logger.LogInformation("Procesando analytics: {Message}", message);

        try
        {
            var evento = JsonSerializer.Deserialize<JsonElement>(message);
            
            // Extraer métricas
            var operationType = evento.GetProperty("OperationType").GetString();
            var timestamp = evento.GetProperty("Timestamp").GetDateTime();

            // Registrar métricas personalizadas
            _logger.LogMetric("EventosProcessados", 1, new Dictionary<string, object>
            {
                { "Tipo", operationType ?? "Unknown" },
                { "Hora", timestamp.Hour }
            });

            // Aquí puedes:
            // - Enviar a Event Hub para streaming analytics
            // - Guardar en Cosmos DB
            // - Enviar a Azure Data Explorer
            // - Actualizar Power BI datasets

            _logger.LogInformation("Métricas registradas para operación {OpType}", operationType);
            
            await Task.CompletedTask;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error procesando analytics");
        }
    }

    [Function("DailyReport")]
    [FixedDelayRetry(5, "00:00:10")]
    public async Task GenerateDailyReport(
        [TimerTrigger("0 0 0 * * *")] TimerInfo timer) // Todos los días a medianoche
    {
        _logger.LogInformation("Generando reporte diario");

        try
        {
            // Generar reporte de métricas del día
            // Enviar por email
            // Guardar en Blob Storage
            
            _logger.LogInformation("Reporte diario generado exitosamente");
            await Task.CompletedTask;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generando reporte diario");
        }
    }
}
```

## Monitoring

### Application Insights Queries

```kusto
// Ver todos los eventos procesados en la última hora
traces
| where timestamp > ago(1h)
| where message contains "Procesando"
| project timestamp, message, severityLevel

// Métricas de rendimiento
customMetrics
| where name == "ProductoEvento"
| summarize count() by bin(timestamp, 5m), tostring(customDimensions.OperationType)
| render timechart

// Errores
exceptions
| where timestamp > ago(1d)
| summarize count() by problemId, outerMessage
| order by count_ desc
```

## Testing Local

```bash
# Iniciar Functions localmente
func start

# Enviar mensaje de prueba
curl -X POST http://localhost:7071/admin/functions/ProcessProductEvents \
  -H "Content-Type: application/json" \
  -d '{"OperationType":"TEST","Timestamp":"2024-01-26T10:00:00Z","Data":"{}"}'
```

## Mejores Prácticas

1. **Idempotencia**: Las functions deben poder ejecutarse múltiples veces con el mismo mensaje
2. **Dead Letter Queue**: Configurar DLQ para mensajes fallidos
3. **Retry Policies**: Implementar políticas de reintento
4. **Circuit Breaker**: Para llamadas a servicios externos
5. **Logging estructurado**: Usar ILogger con propiedades
6. **Health Checks**: Implementar endpoints de salud

