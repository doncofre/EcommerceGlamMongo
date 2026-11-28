namespace Glam.Data.Entities;

/// <summary>
/// Representa un ítem dentro de una venta (un producto vendido).
/// Se almacenan los precios al momento de la venta para mantener
/// el historial real, ya que los precios cambian frecuentemente.
/// </summary>
public class DetalleVenta
{
    public int Id { get; set; }
    public int VentaId { get; set; }
    public int? ProductoId { get; set; }

    /// <summary>Concepto libre (servicio u otro ítem no cargado). Se usa cuando ProductoId es null.</summary>
    public string? Descripcion { get; set; }
    public int Cantidad { get; set; }

    /// <summary>Precio de costo del producto al momento de la venta.</summary>
    public decimal PrecioCompra { get; set; }

    /// <summary>Precio de venta al público al momento de la venta.</summary>
    public decimal PrecioVenta { get; set; }

    /// <summary>Descuento propio del producto aplicado en esta línea (porcentaje).</summary>
    public decimal? Descuento { get; set; }

    /// <summary>Subtotal de esta línea: (PrecioVenta * Cantidad) con descuento aplicado.</summary>
    public decimal Subtotal { get; set; }

    // --- Propiedades de navegación ---
    public Venta Venta { get; set; } = null!;
    public Producto? Producto { get; set; }
}
