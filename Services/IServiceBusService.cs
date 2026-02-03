namespace TiendaRopaApi.Services;

public interface IServiceBusService
{
    Task SendMessageAsync(string messageBody, string operationType);
}
