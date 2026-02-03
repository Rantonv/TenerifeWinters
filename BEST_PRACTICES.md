# Mejores Prácticas y Consideraciones de Seguridad

## ?? Seguridad

### 1. Gestión de Secretos

? **Implementado:**
- Azure Key Vault para almacenar connection strings
- DefaultAzureCredential para autenticación
- Managed Identity para acceso sin credenciales

? **Evitar:**
- Nunca hacer commit de secretos en el código
- No usar connection strings en appsettings.json para producción
- No compartir secretos por correo o chat

### 2. Autenticación y Autorización

**Próximos pasos (no implementado en este ejemplo):**

```csharp
// Agregar autenticación JWT
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.Authority = builder.Configuration["AzureAd:Authority"];
        options.Audience = builder.Configuration["AzureAd:ClientId"];
    });

// Agregar autorización
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdminOnly", policy => 
        policy.RequireRole("Admin"));
});

// En el controlador
[Authorize(Policy = "AdminOnly")]
[HttpDelete("{id}")]
public async Task<ActionResult> DeleteProducto(int id) { }
```

### 3. Validación de Datos

**Implementar DataAnnotations más robustas:**

```csharp
public class ProductoCreateDto
{
    [Required(ErrorMessage = "El nombre es obligatorio")]
    [StringLength(200, MinimumLength = 3, ErrorMessage = "El nombre debe tener entre 3 y 200 caracteres")]
    public string Nombre { get; set; } = string.Empty;

    [Range(0.01, 999999.99, ErrorMessage = "El precio debe estar entre 0.01 y 999999.99")]
    public decimal Precio { get; set; }

    [Range(0, int.MaxValue, ErrorMessage = "El stock no puede ser negativo")]
    public int Stock { get; set; }
}
```

### 4. Rate Limiting

```csharp
// En Program.cs
builder.Services.AddRateLimiter(options =>
{
    options.AddFixedWindowLimiter("fixed", options =>
    {
        options.PermitLimit = 100;
        options.Window = TimeSpan.FromMinutes(1);
        options.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
        options.QueueLimit = 5;
    });
});

// Usar en endpoints
app.MapControllers().RequireRateLimiting("fixed");
```

## ?? Rendimiento

### 1. Caché

```csharp
// Agregar Redis Cache
builder.Services.AddStackExchangeRedisCache(options =>
{
    options.Configuration = builder.Configuration["Redis:ConnectionString"];
    options.InstanceName = "TiendaRopa_";
});

// Usar en el controlador
private readonly IDistributedCache _cache;

[HttpGet("{id}")]
public async Task<ActionResult<ProductoResponseDto>> GetProducto(int id)
{
    var cacheKey = $"producto_{id}";
    var cachedProduct = await _cache.GetStringAsync(cacheKey);
    
    if (!string.IsNullOrEmpty(cachedProduct))
    {
        return Ok(JsonSerializer.Deserialize<ProductoResponseDto>(cachedProduct));
    }
    
    // Buscar en DB y cachear
    var producto = await _context.Productos.FindAsync(id);
    if (producto != null)
    {
        await _cache.SetStringAsync(cacheKey, 
            JsonSerializer.Serialize(producto),
            new DistributedCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5)
            });
    }
    
    return Ok(producto);
}
```

### 2. Paginación

```csharp
public class PaginationParams
{
    private const int MaxPageSize = 100;
    private int _pageSize = 10;
    
    public int PageNumber { get; set; } = 1;
    
    public int PageSize
    {
        get => _pageSize;
        set => _pageSize = value > MaxPageSize ? MaxPageSize : value;
    }
}

[HttpGet]
public async Task<ActionResult<IEnumerable<ProductoResponseDto>>> GetProductos(
    [FromQuery] PaginationParams paginationParams)
{
    var productos = await _context.Productos
        .Where(p => p.Activo)
        .Skip((paginationParams.PageNumber - 1) * paginationParams.PageSize)
        .Take(paginationParams.PageSize)
        .ToListAsync();
        
    var totalCount = await _context.Productos.CountAsync(p => p.Activo);
    
    Response.Headers.Add("X-Total-Count", totalCount.ToString());
    Response.Headers.Add("X-Page-Size", paginationParams.PageSize.ToString());
    Response.Headers.Add("X-Page-Number", paginationParams.PageNumber.ToString());
    
    return Ok(productos);
}
```

### 3. Async/Await Correctamente

? **Bien:**
```csharp
public async Task<ActionResult> GetProductos()
{
    var productos = await _context.Productos.ToListAsync();
    return Ok(productos);
}
```

? **Mal:**
```csharp
public async Task<ActionResult> GetProductos()
{
    var productos = _context.Productos.ToList(); // Sincrónico
    return Ok(productos);
}
```

## ?? Observabilidad

### 1. Application Insights

```csharp
// Agregar paquete
// dotnet add package Microsoft.ApplicationInsights.AspNetCore

// En Program.cs
builder.Services.AddApplicationInsightsTelemetry(options =>
{
    options.ConnectionString = builder.Configuration["ApplicationInsights:ConnectionString"];
});

// Usar en código
private readonly TelemetryClient _telemetry;

public ProductosController(TelemetryClient telemetry)
{
    _telemetry = telemetry;
}

public async Task<ActionResult> GetProducto(int id)
{
    _telemetry.TrackEvent("ProductoConsultado", 
        new Dictionary<string, string> { { "ProductoId", id.ToString() } });
}
```

### 2. Structured Logging

```csharp
// Usar Serilog
builder.Host.UseSerilog((context, configuration) =>
{
    configuration
        .ReadFrom.Configuration(context.Configuration)
        .Enrich.FromLogContext()
        .WriteTo.Console()
        .WriteTo.ApplicationInsights(context.Configuration["ApplicationInsights:ConnectionString"], 
            TelemetryConverter.Traces);
});

// En código
_logger.LogInformation("Producto {ProductoId} consultado por {Usuario}", 
    id, User.Identity?.Name);
```

### 3. Health Checks

```csharp
// En Program.cs
builder.Services.AddHealthChecks()
    .AddSqlServer(builder.Configuration["SqlDatabase:ConnectionString"]!)
    .AddAzureServiceBusTopic(
        builder.Configuration["ServiceBus:ConnectionString"]!,
        builder.Configuration["ServiceBus:QueueName"]!);

app.MapHealthChecks("/health");
app.MapHealthChecks("/health/ready");
app.MapHealthChecks("/health/live");
```

## ?? Resiliencia

### 1. Polly - Retry Policies

```csharp
// Agregar paquete
// dotnet add package Microsoft.Extensions.Http.Polly

// Configurar políticas de reintento
builder.Services.AddHttpClient<IServiceBusService, ServiceBusService>()
    .AddTransientHttpErrorPolicy(policy => 
        policy.WaitAndRetryAsync(3, retryAttempt => 
            TimeSpan.FromSeconds(Math.Pow(2, retryAttempt))))
    .AddTransientHttpErrorPolicy(policy => 
        policy.CircuitBreakerAsync(5, TimeSpan.FromSeconds(30)));
```

### 2. Circuit Breaker para Service Bus

```csharp
public class ServiceBusService : IServiceBusService
{
    private readonly IAsyncPolicy _retryPolicy;
    
    public ServiceBusService()
    {
        _retryPolicy = Policy
            .Handle<ServiceBusException>()
            .WaitAndRetryAsync(3, retryAttempt => 
                TimeSpan.FromSeconds(Math.Pow(2, retryAttempt)),
                onRetry: (exception, timeSpan, retryCount, context) =>
                {
                    _logger.LogWarning($"Reintento {retryCount} después de {timeSpan.TotalSeconds}s");
                });
    }
    
    public async Task SendMessageAsync(string messageBody, string operationType)
    {
        await _retryPolicy.ExecuteAsync(async () =>
        {
            await _sender.SendMessageAsync(message);
        });
    }
}
```

## ?? Testing

### 1. Tests Unitarios

```csharp
public class ProductosControllerTests
{
    [Fact]
    public async Task GetProducto_ReturnsProducto_WhenExists()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<TiendaDbContext>()
            .UseInMemoryDatabase(databaseName: "TestDb")
            .Options;
            
        using var context = new TiendaDbContext(options);
        var mockServiceBus = new Mock<IServiceBusService>();
        var mockLogger = new Mock<ILogger<ProductosController>>();
        
        var controller = new ProductosController(context, mockServiceBus.Object, mockLogger.Object);
        
        // Act
        var result = await controller.GetProducto(1);
        
        // Assert
        Assert.IsType<OkObjectResult>(result.Result);
    }
}
```

### 2. Tests de Integración

```csharp
public class ProductosIntegrationTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;
    
    public ProductosIntegrationTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient();
    }
    
    [Fact]
    public async Task GetProductos_ReturnsSuccessStatusCode()
    {
        var response = await _client.GetAsync("/api/productos");
        response.EnsureSuccessStatusCode();
    }
}
```

## ?? Deployment

### 1. CI/CD Pipeline (Azure DevOps)

```yaml
trigger:
  - main

pool:
  vmImage: 'ubuntu-latest'

variables:
  buildConfiguration: 'Release'

steps:
- task: UseDotNet@2
  inputs:
    version: '8.x'

- task: DotNetCoreCLI@2
  displayName: 'Restore packages'
  inputs:
    command: 'restore'

- task: DotNetCoreCLI@2
  displayName: 'Build'
  inputs:
    command: 'build'
    arguments: '--configuration $(buildConfiguration)'

- task: DotNetCoreCLI@2
  displayName: 'Run tests'
  inputs:
    command: 'test'

- task: DotNetCoreCLI@2
  displayName: 'Publish'
  inputs:
    command: 'publish'
    publishWebProjects: true
    arguments: '--configuration $(buildConfiguration) --output $(Build.ArtifactStagingDirectory)'

- task: AzureRmWebAppDeployment@4
  displayName: 'Deploy to Azure Web App'
  inputs:
    azureSubscription: 'Azure Subscription'
    appType: 'webAppLinux'
    WebAppName: 'app-tiendaropa'
    packageForLinux: '$(Build.ArtifactStagingDirectory)/**/*.zip'
```

## ?? Monitoreo

### Métricas Clave

1. **Disponibilidad**: Uptime del API
2. **Latencia**: Tiempo de respuesta promedio
3. **Errores**: Tasa de errores 4xx y 5xx
4. **Saturación**: CPU, memoria, conexiones DB

### Alertas Recomendadas

```bash
# Crear alerta para errores
az monitor metrics alert create \
  --name "API Errors High" \
  --resource-group rg-tiendaropa \
  --scopes /subscriptions/.../app-tiendaropa \
  --condition "avg Percentage CPU > 80" \
  --window-size 5m \
  --evaluation-frequency 1m
```

## ?? Recursos Adicionales

- [Azure SQL Best Practices](https://docs.microsoft.com/azure/azure-sql/database/best-practices)
- [Service Bus Best Practices](https://docs.microsoft.com/azure/service-bus-messaging/service-bus-performance-improvements)
- [Key Vault Best Practices](https://docs.microsoft.com/azure/key-vault/general/best-practices)
- [ASP.NET Core Performance Best Practices](https://docs.microsoft.com/aspnet/core/performance/performance-best-practices)
