using Azure;
using Azure.AI.OpenAI;
using OpenAI.Chat;

namespace TiendaRopaApi.Services;

public class OpenAIService : IOpenAIService
{
    private readonly AzureOpenAIClient _client;
    private readonly string _deploymentName;
    private readonly ILogger<OpenAIService> _logger;

    public OpenAIService(IConfiguration configuration, ILogger<OpenAIService> logger)
    {
        _logger = logger;
        
        var endpoint = configuration["AzureOpenAI:Endpoint"] 
            ?? throw new InvalidOperationException("AzureOpenAI Endpoint no configurado");
        
        var apiKey = configuration["AzureOpenAI:ApiKey"] 
            ?? throw new InvalidOperationException("AzureOpenAI ApiKey no configurado");
        
        _deploymentName = configuration["AzureOpenAI:DeploymentName"] 
            ?? throw new InvalidOperationException("AzureOpenAI DeploymentName no configurado");

        _client = new AzureOpenAIClient(new Uri(endpoint), new AzureKeyCredential(apiKey));
    }

    public async Task<string> GenerarDescripcionProducto(string nombreProducto, string? categoria = null)
    {
        try
        {
            var systemPrompt = @"Eres un experto en marketing de moda y retail. 
Tu tarea es generar descripciones atractivas y persuasivas para productos de ropa.
Las descripciones deben ser:
- Concisas (2-3 frases)
- Destacar beneficios y características
- Usar lenguaje emocional y evocativo
- Orientadas a la venta";

            var userPrompt = categoria != null
                ? $"Genera una descripción para el producto '{nombreProducto}' de la categoría '{categoria}'"
                : $"Genera una descripción para el producto '{nombreProducto}'";

            var chatClient = _client.GetChatClient(_deploymentName);
            
            var completion = await chatClient.CompleteChatAsync(
            [
                new SystemChatMessage(systemPrompt),
                new UserChatMessage(userPrompt)
            ]);

            var description = completion.Value.Content[0].Text;
            
            _logger.LogInformation("Descripción generada para producto: {Producto}", nombreProducto);
            
            return description;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generando descripción para {Producto}", nombreProducto);
            throw;
        }
    }

    public async Task<string> GenerarRecomendaciones(List<string> productosComprados)
    {
        try
        {
            var systemPrompt = @"Eres un asistente de recomendaciones de productos de moda.
Basándote en los productos que el cliente ha comprado, sugiere 3-5 productos complementarios.
Explica brevemente por qué cada recomendación es apropiada.";

            var userPrompt = $"El cliente ha comprado: {string.Join(", ", productosComprados)}. ¿Qué productos le recomendarías?";

            var chatClient = _client.GetChatClient(_deploymentName);
            
            var completion = await chatClient.CompleteChatAsync(
            [
                new SystemChatMessage(systemPrompt),
                new UserChatMessage(userPrompt)
            ]);

            var recommendations = completion.Value.Content[0].Text;
            
            _logger.LogInformation("Recomendaciones generadas para {Count} productos", productosComprados.Count);
            
            return recommendations;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generando recomendaciones");
            throw;
        }
    }

    public async Task<string> AnalizarSentimiento(string textoReview)
    {
        try
        {
            var systemPrompt = @"Eres un analista de sentimientos. 
Analiza el sentimiento de reseñas de productos y clasifícalo como:
- Positivo
- Neutral
- Negativo

Además, proporciona un resumen breve de los puntos clave mencionados.
Formato de respuesta:
Sentimiento: [Positivo/Neutral/Negativo]
Resumen: [Breve resumen de la reseña]";

            var userPrompt = $"Analiza el siguiente review: {textoReview}";

            var chatClient = _client.GetChatClient(_deploymentName);
            
            var completion = await chatClient.CompleteChatAsync(
            [
                new SystemChatMessage(systemPrompt),
                new UserChatMessage(userPrompt)
            ]);

            var sentiment = completion.Value.Content[0].Text;
            
            _logger.LogInformation("Sentimiento analizado");
            
            return sentiment;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error analizando sentimiento");
            throw;
        }
    }

    public async Task<string> GenerarRespuestaCliente(string preguntaCliente)
    {
        try
        {
            var systemPrompt = @"Eres un asistente virtual de atención al cliente para TiendaRopa.
Responde preguntas sobre productos, políticas de devolución, envíos, etc.
Sé amable, profesional y conciso.
Si no sabes la respuesta, sugiere contactar con soporte.

Información de la tienda:
- Envío gratuito en compras superiores a €50
- Devoluciones gratis en 30 días
- Horario de atención: Lunes a Viernes 9:00-18:00
- Email: soporte@tiendaropa.com";

            var userPrompt = preguntaCliente;

            var chatClient = _client.GetChatClient(_deploymentName);
            
            var completion = await chatClient.CompleteChatAsync(
            [
                new SystemChatMessage(systemPrompt),
                new UserChatMessage(userPrompt)
            ]);

            var response = completion.Value.Content[0].Text;
            
            _logger.LogInformation("Respuesta generada para pregunta del cliente");
            
            return response;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generando respuesta para cliente");
            throw;
        }
    }
}
