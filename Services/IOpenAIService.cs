namespace TiendaRopaApi.Services;

public interface IOpenAIService
{
    Task<string> GenerarDescripcionProducto(string nombreProducto, string? categoria = null);
    Task<string> GenerarRecomendaciones(List<string> productosComprados);
    Task<string> AnalizarSentimiento(string textoReview);
    Task<string> GenerarRespuestaCliente(string preguntaCliente);
}
