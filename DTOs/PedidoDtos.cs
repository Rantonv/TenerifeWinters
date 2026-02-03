using System.ComponentModel.DataAnnotations;

namespace TiendaRopaApi.DTOs;

public class PedidoCreateDto
{
    [Required(ErrorMessage = "El nombre del cliente es obligatorio")]
    [MaxLength(200)]
    public string ClienteNombre { get; set; } = string.Empty;

    [Required(ErrorMessage = "El email del cliente es obligatorio")]
    [EmailAddress(ErrorMessage = "Email inválido")]
    [MaxLength(200)]
    public string ClienteEmail { get; set; } = string.Empty;

    [Required(ErrorMessage = "Debe incluir al menos un producto")]
    [MinLength(1, ErrorMessage = "Debe incluir al menos un producto")]
    public List<DetallePedidoCreateDto> Detalles { get; set; } = new();
}

public class DetallePedidoCreateDto
{
    [Required]
    [Range(1, int.MaxValue, ErrorMessage = "ProductoId debe ser mayor a 0")]
    public int ProductoId { get; set; }

    [Required]
    [Range(1, 1000, ErrorMessage = "La cantidad debe estar entre 1 y 1000")]
    public int Cantidad { get; set; }
}

public class PedidoResponseDto
{
    public int Id { get; set; }
    public string ClienteNombre { get; set; } = string.Empty;
    public string ClienteEmail { get; set; } = string.Empty;
    public decimal Total { get; set; }
    public string Estado { get; set; } = string.Empty;
    public DateTime FechaCreacion { get; set; }
    public DateTime? FechaActualizacion { get; set; }
    public List<DetallePedidoResponseDto> Detalles { get; set; } = new();
}

public class DetallePedidoResponseDto
{
    public int Id { get; set; }
    public int ProductoId { get; set; }
    public string ProductoNombre { get; set; } = string.Empty;
    public int Cantidad { get; set; }
    public decimal PrecioUnitario { get; set; }
    public decimal Subtotal { get; set; }
}

public class PedidoEstadoUpdateDto
{
    [Required]
    [MaxLength(50)]
    public string Estado { get; set; } = string.Empty;
}
