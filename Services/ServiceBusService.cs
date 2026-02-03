using Azure.Messaging.ServiceBus;
using System.Text.Json;

namespace TiendaRopaApi.Services;

public class ServiceBusService : IServiceBusService, IAsyncDisposable
{
    private readonly ServiceBusClient _client;
    private readonly ServiceBusSender _sender;
    private readonly ILogger<ServiceBusService> _logger;
    private readonly string _queueName;

    public ServiceBusService(IConfiguration configuration, ILogger<ServiceBusService> logger)
    {
        _logger = logger;
        var connectionString = configuration["ServiceBus:ConnectionString"] 
            ?? throw new InvalidOperationException("ServiceBus ConnectionString no configurado");
        
        _queueName = configuration["ServiceBus:QueueName"] 
            ?? throw new InvalidOperationException("ServiceBus QueueName no configurado");

        _client = new ServiceBusClient(connectionString);
        _sender = _client.CreateSender(_queueName);
    }

    public async Task SendMessageAsync(string messageBody, string operationType)
    {
        try
        {
            var messageData = new
            {
                OperationType = operationType,
                Timestamp = DateTime.UtcNow,
                Data = messageBody
            };

            var jsonMessage = JsonSerializer.Serialize(messageData);
            var message = new ServiceBusMessage(jsonMessage)
            {
                ContentType = "application/json",
                Subject = operationType
            };

            await _sender.SendMessageAsync(message);
            _logger.LogInformation("Mensaje enviado a Service Bus. Operación: {OperationType}", operationType);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al enviar mensaje a Service Bus");
            throw;
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_sender != null)
            await _sender.DisposeAsync();
        
        if (_client != null)
            await _client.DisposeAsync();
    }
}
