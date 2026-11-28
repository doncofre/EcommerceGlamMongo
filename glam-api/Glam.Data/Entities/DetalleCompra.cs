namespace Glam.Data.Entities;

/// <summary>
/// Representa un ítem dentro de una compra a proveedor.
/// Al confirmar la compra, la cantidad se suma al stock del producto.
/// </summary>
public class DetalleCompra
{
    public int Id { get; set; }
    public int CompraId { get; set; }
    public int ProductoId { get; set; }
    public int Cantidad { get; set; }
    public decimal PrecioUnitario { get; set; }

    /// <summary>Subtotal = PrecioUnitario * Cantidad.</summary>
    public decimal Subtotal { get; set; }

    // --- Propiedades de navegación ---
    public Compra Compra { get; set; } = null!;
    public Producto Producto { get; set; } = null!;
}
