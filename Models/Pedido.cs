using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TiendaRopaApi.Models;

[Table("Pedidos")]
public class Pedido
{
    [Key]
    public int Id { get; set; }

    [Required]
    [MaxLength(200)]
    public string ClienteNombre { get; set; } = string.Empty;

    [Required]
    [MaxLength(200)]
    [EmailAddress]
    public string ClienteEmail { get; set; } = string.Empty;

    [Column(TypeName = "decimal(18,2)")]
    public decimal Total { get; set; }

    [MaxLength(50)]
    public string Estado { get; set; } = "Pendiente";

    public DateTime FechaCreacion { get; set; } = DateTime.UtcNow;

    public DateTime? FechaActualizacion { get; set; }

    // Navegación
    public ICollection<DetallePedido> Detalles { get; set; } = new List<DetallePedido>();
}

[Table("DetallesPedido")]
public class DetallePedido
{
    [Key]
    public int Id { get; set; }

    public int PedidoId { get; set; }

    public int ProductoId { get; set; }

    [Required]
    [MaxLength(200)]
    public string ProductoNombre { get; set; } = string.Empty;

    public int Cantidad { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal PrecioUnitario { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal Subtotal { get; set; }

    // Navegación
    [ForeignKey(nameof(PedidoId))]
    public Pedido Pedido { get; set; } = null!;

    [ForeignKey(nameof(ProductoId))]
    public Producto Producto { get; set; } = null!;
}
