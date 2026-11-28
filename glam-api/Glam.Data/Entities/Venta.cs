namespace Glam.Data.Entities;

/// <summary>
/// Representa una venta realizada, ya sea online o presencial en el local.
/// UsuarioId puede ser null para ventas presenciales anónimas (clientes sin cuenta).
/// </summary>
public class Venta
{
    public int Id { get; set; }

    /// <summary>
    /// Usuario que realizó la compra. Null si es una venta presencial anónima.
    /// </summary>
    public int? UsuarioId { get; set; }

    public DateTime FechaVenta { get; set; }

    /// <summary>Suma de los subtotales de todos los productos, antes de aplicar descuentos.</summary>
    public decimal Subtotal { get; set; }

    /// <summary>Porcentaje del descuento principal aplicado (el mayor disponible).</summary>
    public decimal? DescuentoPrincipal { get; set; }

    /// <summary>
    /// Origen del descuento principal aplicado.
    /// Ej: "Global", "TipoCliente", "Categoria". Null si no se aclaró o no aplica.
    /// </summary>
    public string? OrigenDescuento { get; set; }

    /// <summary>Cupón utilizado en esta venta, si se aplicó alguno.</summary>
    public int? CuponId { get; set; }

    /// <summary>Porcentaje del cupón aplicado, si se usó uno.</summary>
    public decimal? DescuentoCupon { get; set; }

    /// <summary>Monto final a cobrar, después de todos los descuentos.</summary>
    public decimal Total { get; set; }

    public int EstadoVentaId { get; set; }

    /// <summary>True si la venta se realizó de forma presencial en el local.</summary>
    public bool EsVentaLocal { get; set; } = false;

    public string? Observaciones { get; set; }

    // --- Propiedades de navegación ---
    public Usuario? Usuario { get; set; }
    public TipoEstadoVenta EstadoVenta { get; set; } = null!;
    public Cupon? Cupon { get; set; }
    public ICollection<DetalleVenta> Detalles { get; set; } = new List<DetalleVenta>();
    public ICollection<Pago> Pagos { get; set; } = new List<Pago>();
    public Envio? Envio { get; set; }
}
