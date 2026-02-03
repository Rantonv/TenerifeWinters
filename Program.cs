using Azure.Identity;
using Microsoft.EntityFrameworkCore;
using TiendaRopaApi.Data;
using TiendaRopaApi.Services;

var builder = WebApplication.CreateBuilder(args);

// Configurar Azure Key Vault
var keyVaultUri = builder.Configuration["KeyVault:Uri"];
if (!string.IsNullOrEmpty(keyVaultUri))
{
    builder.Configuration.AddAzureKeyVault(
        new Uri(keyVaultUri),
        new DefaultAzureCredential());
}

// Add services to the container
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
    {
        Title = "TiendaRopa API - Integración Moderna",
        Version = "v1",
        Description = @"API completa con integración de servicios Azure:
        - Azure SQL Database
        - Azure Key Vault
        - Azure Service Bus
        - Azure OpenAI (opcional)
        
        Demostrando Event-Driven Architecture y patrones de integración modernos."
    });
});

// Configurar DbContext con SQL Server
builder.Services.AddDbContext<TiendaDbContext>(options =>
{
    var connectionString = builder.Configuration["SqlDatabase:ConnectionString"];
    options.UseSqlServer(connectionString);
});

// Registrar servicios
builder.Services.AddScoped<IServiceBusService, ServiceBusService>();

// Registrar OpenAI Service (opcional - solo si está configurado)
var openAIEndpoint = builder.Configuration["AzureOpenAI:Endpoint"];
if (!string.IsNullOrEmpty(openAIEndpoint))
{
    builder.Services.AddScoped<IOpenAIService, OpenAIService>();
    builder.Logging.AddConsole().SetMinimumLevel(LogLevel.Information);
}

// Configurar CORS si es necesario
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

// Health Checks
builder.Services.AddHealthChecks()
    .AddDbContextCheck<TiendaDbContext>("database");

var app = builder.Build();

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "TiendaRopa API v1");
        c.RoutePrefix = string.Empty; // Swagger en la raíz
    });
}

app.UseHttpsRedirection();
app.UseCors("AllowAll");
app.UseAuthorization();
app.MapControllers();

// Health check endpoint
app.MapHealthChecks("/health");

app.Run();
