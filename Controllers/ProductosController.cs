using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TiendaRopaApi.Data;
using TiendaRopaApi.DTOs;
using TiendaRopaApi.Models;
using TiendaRopaApi.Services;
using System.Text.Json;

namespace TiendaRopaApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProductosController : ControllerBase
{
    private readonly TiendaDbContext _context;
    private readonly IServiceBusService _serviceBusService;
    private readonly ILogger<ProductosController> _logger;
    private readonly IOpenAIService? _openAIService;

    public ProductosController(
        TiendaDbContext context, 
        IServiceBusService serviceBusService,
        ILogger<ProductosController> logger,
        IOpenAIService? openAIService = null)
    {
        _context = context;
        _serviceBusService = serviceBusService;
        _logger = logger;
        _openAIService = openAIService;
    }

    /// <summary>
    /// Obtiene todos los productos
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<ProductoResponseDto>>> GetProductos()
    {
        try
        {
            var productos = await _context.Productos
                .Where(p => p.Activo)
                .Select(p => new ProductoResponseDto
                {
                    Id = p.Id,
                    Nombre = p.Nombre,
                    Descripcion = p.Descripcion,
                    Precio = p.Precio,
                    Stock = p.Stock,
                    Categoria = p.Categoria,
                    FechaCreacion = p.FechaCreacion,
                    FechaActualizacion = p.FechaActualizacion,
                    Activo = p.Activo
                })
                .ToListAsync();

            // Enviar notificación a Service Bus
            await _serviceBusService.SendMessageAsync(
                JsonSerializer.Serialize(new { Count = productos.Count }),
                "CONSULTA_PRODUCTOS");

            return Ok(productos);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al consultar productos");
            return StatusCode(500, "Error al consultar productos");
        }
    }

    /// <summary>
    /// Obtiene un producto por ID
    /// </summary>
    [HttpGet("{id}")]
    public async Task<ActionResult<ProductoResponseDto>> GetProducto(int id)
    {
        try
        {
            var producto = await _context.Productos.FindAsync(id);

            if (producto == null)
            {
                return NotFound($"Producto con ID {id} no encontrado");
            }

            var response = new ProductoResponseDto
            {
                Id = producto.Id,
                Nombre = producto.Nombre,
                Descripcion = producto.Descripcion,
                Precio = producto.Precio,
                Stock = producto.Stock,
                Categoria = producto.Categoria,
                FechaCreacion = producto.FechaCreacion,
                FechaActualizacion = producto.FechaActualizacion,
                Activo = producto.Activo
            };

            // Enviar notificación a Service Bus
            await _serviceBusService.SendMessageAsync(
                JsonSerializer.Serialize(response),
                "CONSULTA_PRODUCTO");

            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al consultar producto {ProductoId}", id);
            return StatusCode(500, "Error al consultar producto");
        }
    }

    /// <summary>
    /// Crea un nuevo producto
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<ProductoResponseDto>> CreateProducto(ProductoCreateDto productoDto)
    {
        try
        {
            var producto = new Producto
            {
                Nombre = productoDto.Nombre,
                Descripcion = productoDto.Descripcion,
                Precio = productoDto.Precio,
                Stock = productoDto.Stock,
                Categoria = productoDto.Categoria,
                FechaCreacion = DateTime.UtcNow,
                Activo = true
            };

            _context.Productos.Add(producto);
            await _context.SaveChangesAsync();

            var response = new ProductoResponseDto
            {
                Id = producto.Id,
                Nombre = producto.Nombre,
                Descripcion = producto.Descripcion,
                Precio = producto.Precio,
                Stock = producto.Stock,
                Categoria = producto.Categoria,
                FechaCreacion = producto.FechaCreacion,
                FechaActualizacion = producto.FechaActualizacion,
                Activo = producto.Activo
            };

            // Enviar notificación a Service Bus
            await _serviceBusService.SendMessageAsync(
                JsonSerializer.Serialize(response),
                "CREACION_PRODUCTO");

            return CreatedAtAction(nameof(GetProducto), new { id = producto.Id }, response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al crear producto");
            return StatusCode(500, "Error al crear producto");
        }
    }

    /// <summary>
    /// Actualiza un producto existente
    /// </summary>
    [HttpPut("{id}")]
    public async Task<ActionResult<ProductoResponseDto>> UpdateProducto(int id, ProductoUpdateDto productoDto)
    {
        try
        {
            var producto = await _context.Productos.FindAsync(id);

            if (producto == null)
            {
                return NotFound($"Producto con ID {id} no encontrado");
            }

            // Actualizar solo los campos que no son null
            if (productoDto.Nombre != null)
                producto.Nombre = productoDto.Nombre;
            
            if (productoDto.Descripcion != null)
                producto.Descripcion = productoDto.Descripcion;
            
            if (productoDto.Precio.HasValue)
                producto.Precio = productoDto.Precio.Value;
            
            if (productoDto.Stock.HasValue)
                producto.Stock = productoDto.Stock.Value;
            
            if (productoDto.Categoria != null)
                producto.Categoria = productoDto.Categoria;
            
            if (productoDto.Activo.HasValue)
                producto.Activo = productoDto.Activo.Value;

            producto.FechaActualizacion = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            var response = new ProductoResponseDto
            {
                Id = producto.Id,
                Nombre = producto.Nombre,
                Descripcion = producto.Descripcion,
                Precio = producto.Precio,
                Stock = producto.Stock,
                Categoria = producto.Categoria,
                FechaCreacion = producto.FechaCreacion,
                FechaActualizacion = producto.FechaActualizacion,
                Activo = producto.Activo
            };

            // Enviar notificación a Service Bus
            await _serviceBusService.SendMessageAsync(
                JsonSerializer.Serialize(response),
                "ACTUALIZACION_PRODUCTO");

            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al actualizar producto {ProductoId}", id);
            return StatusCode(500, "Error al actualizar producto");
        }
    }

    /// <summary>
    /// Elimina un producto (borrado lógico)
    /// </summary>
    [HttpDelete("{id}")]
    public async Task<ActionResult> DeleteProducto(int id)
    {
        try
        {
            var producto = await _context.Productos.FindAsync(id);

            if (producto == null)
            {
                return NotFound($"Producto con ID {id} no encontrado");
            }

            // Borrado lógico
            producto.Activo = false;
            producto.FechaActualizacion = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            // Enviar notificación a Service Bus
            await _serviceBusService.SendMessageAsync(
                JsonSerializer.Serialize(new { Id = id, Nombre = producto.Nombre }),
                "ELIMINACION_PRODUCTO");

            return NoContent();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al eliminar producto {ProductoId}", id);
            return StatusCode(500, "Error al eliminar producto");
        }
    }

    /// <summary>
    /// Busca productos por categoría
    /// </summary>
    [HttpGet("categoria/{categoria}")]
    public async Task<ActionResult<IEnumerable<ProductoResponseDto>>> GetProductosByCategoria(string categoria)
    {
        try
        {
            var productos = await _context.Productos
                .Where(p => p.Activo && p.Categoria == categoria)
                .Select(p => new ProductoResponseDto
                {
                    Id = p.Id,
                    Nombre = p.Nombre,
                    Descripcion = p.Descripcion,
                    Precio = p.Precio,
                    Stock = p.Stock,
                    Categoria = p.Categoria,
                    FechaCreacion = p.FechaCreacion,
                    FechaActualizacion = p.FechaActualizacion,
                    Activo = p.Activo
                })
                .ToListAsync();

            // Enviar notificación a Service Bus
            await _serviceBusService.SendMessageAsync(
                JsonSerializer.Serialize(new { Categoria = categoria, Count = productos.Count }),
                "CONSULTA_POR_CATEGORIA");

            return Ok(productos);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al consultar productos por categoría {Categoria}", categoria);
            return StatusCode(500, "Error al consultar productos");
        }
    }

    /// <summary>
    /// Genera una descripción automática usando IA para un producto
    /// </summary>
    [HttpPost("{id}/generar-descripcion")]
    public async Task<ActionResult<string>> GenerarDescripcion(int id)
    {
        if (_openAIService == null)
        {
            return BadRequest("Servicio de IA no está configurado");
        }

        try
        {
            var producto = await _context.Productos.FindAsync(id);
            
            if (producto == null)
            {
                return NotFound($"Producto con ID {id} no encontrado");
            }

            var descripcion = await _openAIService.GenerarDescripcionProducto(
                producto.Nombre, 
                producto.Categoria);

            // Opcionalmente actualizar el producto
            // producto.Descripcion = descripcion;
            // await _context.SaveChangesAsync();

            return Ok(new 
            { 
                productoId = id,
                nombre = producto.Nombre,
                descripcionGenerada = descripcion,
                mensaje = "Descripción generada con IA. Revísala antes de aplicarla." 
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generando descripción para producto {ProductoId}", id);
            return StatusCode(500, "Error al generar descripción");
        }
    }

    /// <summary>
    /// Obtiene recomendaciones de productos usando IA basado en IDs de productos
    /// </summary>
    [HttpPost("recomendaciones")]
    public async Task<ActionResult<string>> ObtenerRecomendaciones([FromBody] List<int> productosIds)
    {
        if (_openAIService == null)
        {
            return BadRequest("Servicio de IA no está configurado");
        }

        try
        {
            var productos = await _context.Productos
                .Where(p => productosIds.Contains(p.Id))
                .Select(p => p.Nombre)
                .ToListAsync();

            if (!productos.Any())
            {
                return BadRequest("No se encontraron productos con los IDs proporcionados");
            }

            var recomendaciones = await _openAIService.GenerarRecomendaciones(productos);

            await _serviceBusService.SendMessageAsync(
                JsonSerializer.Serialize(new { ProductosIds = productosIds, Recomendaciones = recomendaciones }),
                "IA_RECOMENDACIONES_GENERADAS");

            return Ok(new 
            { 
                productosBase = productos,
                recomendaciones = recomendaciones 
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generando recomendaciones");
            return StatusCode(500, "Error al generar recomendaciones");
        }
    }

    /// <summary>
    /// Analiza el sentimiento de un texto (review) usando IA
    /// </summary>
    [HttpPost("analizar-review")]
    public async Task<ActionResult<string>> AnalizarReview([FromBody] string textoReview)
    {
        if (_openAIService == null)
        {
            return BadRequest("Servicio de IA no está configurado");
        }

        try
        {
            if (string.IsNullOrWhiteSpace(textoReview))
            {
                return BadRequest("El texto del review no puede estar vacío");
            }

            var analisis = await _openAIService.AnalizarSentimiento(textoReview);

            return Ok(new 
            { 
                reviewOriginal = textoReview,
                analisis = analisis 
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error analizando review");
            return StatusCode(500, "Error al analizar review");
        }
    }

    /// <summary>
    /// Chatbot para responder preguntas de clientes usando IA
    /// </summary>
    [HttpPost("chatbot")]
    public async Task<ActionResult<string>> Chatbot([FromBody] string pregunta)
    {
        if (_openAIService == null)
        {
            return BadRequest("Servicio de IA no está configurado");
        }

        try
        {
            if (string.IsNullOrWhiteSpace(pregunta))
            {
                return BadRequest("La pregunta no puede estar vacía");
            }

            var respuesta = await _openAIService.GenerarRespuestaCliente(pregunta);

            await _serviceBusService.SendMessageAsync(
                JsonSerializer.Serialize(new { Pregunta = pregunta, Respuesta = respuesta }),
                "IA_CHATBOT_RESPUESTA");

            return Ok(new 
            { 
                pregunta = pregunta,
                respuesta = respuesta 
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error en chatbot");
            return StatusCode(500, "Error al procesar pregunta");
        }
    }
}
