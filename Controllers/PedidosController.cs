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
public class PedidosController : ControllerBase
{
    private readonly TiendaDbContext _context;
    private readonly IServiceBusService _serviceBusService;
    private readonly ILogger<PedidosController> _logger;

    public PedidosController(
        TiendaDbContext context,
        IServiceBusService serviceBusService,
        ILogger<PedidosController> logger)
    {
        _context = context;
        _serviceBusService = serviceBusService;
        _logger = logger;
    }

    /// <summary>
    /// Obtiene todos los pedidos
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<PedidoResponseDto>>> GetPedidos()
    {
        try
        {
            var pedidos = await _context.Pedidos
                .Include(p => p.Detalles)
                .Select(p => new PedidoResponseDto
                {
                    Id = p.Id,
                    ClienteNombre = p.ClienteNombre,
                    ClienteEmail = p.ClienteEmail,
                    Total = p.Total,
                    Estado = p.Estado,
                    FechaCreacion = p.FechaCreacion,
                    FechaActualizacion = p.FechaActualizacion,
                    Detalles = p.Detalles.Select(d => new DetallePedidoResponseDto
                    {
                        Id = d.Id,
                        ProductoId = d.ProductoId,
                        ProductoNombre = d.ProductoNombre,
                        Cantidad = d.Cantidad,
                        PrecioUnitario = d.PrecioUnitario,
                        Subtotal = d.Subtotal
                    }).ToList()
                })
                .ToListAsync();

            await _serviceBusService.SendMessageAsync(
                JsonSerializer.Serialize(new { Count = pedidos.Count }),
                "CONSULTA_PEDIDOS");

            return Ok(pedidos);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al consultar pedidos");
            return StatusCode(500, "Error al consultar pedidos");
        }
    }

    /// <summary>
    /// Obtiene un pedido por ID
    /// </summary>
    [HttpGet("{id}")]
    public async Task<ActionResult<PedidoResponseDto>> GetPedido(int id)
    {
        try
        {
            var pedido = await _context.Pedidos
                .Include(p => p.Detalles)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (pedido == null)
            {
                return NotFound($"Pedido con ID {id} no encontrado");
            }

            var response = new PedidoResponseDto
            {
                Id = pedido.Id,
                ClienteNombre = pedido.ClienteNombre,
                ClienteEmail = pedido.ClienteEmail,
                Total = pedido.Total,
                Estado = pedido.Estado,
                FechaCreacion = pedido.FechaCreacion,
                FechaActualizacion = pedido.FechaActualizacion,
                Detalles = pedido.Detalles.Select(d => new DetallePedidoResponseDto
                {
                    Id = d.Id,
                    ProductoId = d.ProductoId,
                    ProductoNombre = d.ProductoNombre,
                    Cantidad = d.Cantidad,
                    PrecioUnitario = d.PrecioUnitario,
                    Subtotal = d.Subtotal
                }).ToList()
            };

            await _serviceBusService.SendMessageAsync(
                JsonSerializer.Serialize(response),
                "CONSULTA_PEDIDO");

            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al consultar pedido {PedidoId}", id);
            return StatusCode(500, "Error al consultar pedido");
        }
    }

    /// <summary>
    /// Crea un nuevo pedido
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<PedidoResponseDto>> CreatePedido(PedidoCreateDto pedidoDto)
    {
        using var transaction = await _context.Database.BeginTransactionAsync();
        
        try
        {
            // Validar stock disponible
            var productosIds = pedidoDto.Detalles.Select(d => d.ProductoId).ToList();
            var productos = await _context.Productos
                .Where(p => productosIds.Contains(p.Id) && p.Activo)
                .ToDictionaryAsync(p => p.Id);

            foreach (var detalle in pedidoDto.Detalles)
            {
                if (!productos.ContainsKey(detalle.ProductoId))
                {
                    return BadRequest($"Producto con ID {detalle.ProductoId} no encontrado o inactivo");
                }

                var producto = productos[detalle.ProductoId];
                if (producto.Stock < detalle.Cantidad)
                {
                    return BadRequest($"Stock insuficiente para {producto.Nombre}. Disponible: {producto.Stock}, Solicitado: {detalle.Cantidad}");
                }
            }

            // Crear pedido
            var pedido = new Pedido
            {
                ClienteNombre = pedidoDto.ClienteNombre,
                ClienteEmail = pedidoDto.ClienteEmail,
                Estado = "Pendiente",
                FechaCreacion = DateTime.UtcNow
            };

            _context.Pedidos.Add(pedido);
            await _context.SaveChangesAsync();

            // Crear detalles y reducir stock
            decimal total = 0;
            foreach (var detalleDto in pedidoDto.Detalles)
            {
                var producto = productos[detalleDto.ProductoId];
                var subtotal = producto.Precio * detalleDto.Cantidad;
                total += subtotal;

                var detalle = new DetallePedido
                {
                    PedidoId = pedido.Id,
                    ProductoId = producto.Id,
                    ProductoNombre = producto.Nombre,
                    Cantidad = detalleDto.Cantidad,
                    PrecioUnitario = producto.Precio,
                    Subtotal = subtotal
                };

                _context.DetallesPedido.Add(detalle);

                // Reducir stock
                producto.Stock -= detalleDto.Cantidad;
                producto.FechaActualizacion = DateTime.UtcNow;
            }

            pedido.Total = total;
            await _context.SaveChangesAsync();

            await transaction.CommitAsync();

            // Preparar response
            var response = new PedidoResponseDto
            {
                Id = pedido.Id,
                ClienteNombre = pedido.ClienteNombre,
                ClienteEmail = pedido.ClienteEmail,
                Total = pedido.Total,
                Estado = pedido.Estado,
                FechaCreacion = pedido.FechaCreacion,
                Detalles = pedido.Detalles.Select(d => new DetallePedidoResponseDto
                {
                    Id = d.Id,
                    ProductoId = d.ProductoId,
                    ProductoNombre = d.ProductoNombre,
                    Cantidad = d.Cantidad,
                    PrecioUnitario = d.PrecioUnitario,
                    Subtotal = d.Subtotal
                }).ToList()
            };

            // Enviar notificación a Service Bus
            await _serviceBusService.SendMessageAsync(
                JsonSerializer.Serialize(new
                {
                    PedidoId = pedido.Id,
                    Cliente = pedido.ClienteNombre,
                    Email = pedido.ClienteEmail,
                    Total = pedido.Total,
                    CantidadItems = pedido.Detalles.Count,
                    Productos = pedido.Detalles.Select(d => new
                    {
                        d.ProductoNombre,
                        d.Cantidad,
                        d.Subtotal
                    })
                }),
                "PEDIDO_CREADO");

            _logger.LogInformation("Pedido {PedidoId} creado exitosamente para {Cliente}", pedido.Id, pedido.ClienteNombre);

            return CreatedAtAction(nameof(GetPedido), new { id = pedido.Id }, response);
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            _logger.LogError(ex, "Error al crear pedido");
            return StatusCode(500, "Error al crear pedido");
        }
    }

    /// <summary>
    /// Actualiza el estado de un pedido
    /// </summary>
    [HttpPatch("{id}/estado")]
    public async Task<ActionResult<PedidoResponseDto>> UpdateEstado(int id, PedidoEstadoUpdateDto estadoDto)
    {
        try
        {
            var pedido = await _context.Pedidos
                .Include(p => p.Detalles)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (pedido == null)
            {
                return NotFound($"Pedido con ID {id} no encontrado");
            }

            var estadoAnterior = pedido.Estado;
            pedido.Estado = estadoDto.Estado;
            pedido.FechaActualizacion = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            var response = new PedidoResponseDto
            {
                Id = pedido.Id,
                ClienteNombre = pedido.ClienteNombre,
                ClienteEmail = pedido.ClienteEmail,
                Total = pedido.Total,
                Estado = pedido.Estado,
                FechaCreacion = pedido.FechaCreacion,
                FechaActualizacion = pedido.FechaActualizacion,
                Detalles = pedido.Detalles.Select(d => new DetallePedidoResponseDto
                {
                    Id = d.Id,
                    ProductoId = d.ProductoId,
                    ProductoNombre = d.ProductoNombre,
                    Cantidad = d.Cantidad,
                    PrecioUnitario = d.PrecioUnitario,
                    Subtotal = d.Subtotal
                }).ToList()
            };

            // Enviar notificación a Service Bus
            await _serviceBusService.SendMessageAsync(
                JsonSerializer.Serialize(new
                {
                    PedidoId = id,
                    EstadoAnterior = estadoAnterior,
                    EstadoNuevo = pedido.Estado,
                    Cliente = pedido.ClienteNombre,
                    Email = pedido.ClienteEmail
                }),
                "PEDIDO_ESTADO_ACTUALIZADO");

            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al actualizar estado del pedido {PedidoId}", id);
            return StatusCode(500, "Error al actualizar estado del pedido");
        }
    }

    /// <summary>
    /// Obtiene pedidos por email del cliente
    /// </summary>
    [HttpGet("cliente/{email}")]
    public async Task<ActionResult<IEnumerable<PedidoResponseDto>>> GetPedidosByCliente(string email)
    {
        try
        {
            var pedidos = await _context.Pedidos
                .Include(p => p.Detalles)
                .Where(p => p.ClienteEmail == email)
                .Select(p => new PedidoResponseDto
                {
                    Id = p.Id,
                    ClienteNombre = p.ClienteNombre,
                    ClienteEmail = p.ClienteEmail,
                    Total = p.Total,
                    Estado = p.Estado,
                    FechaCreacion = p.FechaCreacion,
                    FechaActualizacion = p.FechaActualizacion,
                    Detalles = p.Detalles.Select(d => new DetallePedidoResponseDto
                    {
                        Id = d.Id,
                        ProductoId = d.ProductoId,
                        ProductoNombre = d.ProductoNombre,
                        Cantidad = d.Cantidad,
                        PrecioUnitario = d.PrecioUnitario,
                        Subtotal = d.Subtotal
                    }).ToList()
                })
                .ToListAsync();

            return Ok(pedidos);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al consultar pedidos del cliente {Email}", email);
            return StatusCode(500, "Error al consultar pedidos del cliente");
        }
    }
}
