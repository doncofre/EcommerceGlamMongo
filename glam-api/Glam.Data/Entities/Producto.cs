namespace Glam.Data.Entities;

/// <summary>
/// Representa un producto del catálogo de Glam.
/// Solo CategoriaId y PrecioVenta son obligatorios; el resto puede completarse después.
/// </summary>
public class Producto
{
    public int Id { get; set; }

    /// <summary>Categoría a la que pertenece el producto. Obligatorio.</summary>
    public int CategoriaId { get; set; }

    public int? ProveedorId { get; set; }
    public string? Nombre { get; set; }
    public string? Marca { get; set; }
    public string? CodigoBarra { get; set; }

    /// <summary>Variante del producto (color, tono, número). Opcional: varias filas pueden compartir código de barra con distinta variante.</summary>
    public string? Variante { get; set; }
    public string? Descripcion { get; set; }
    public string? ImagenUrl { get; set; }

    /// <summary>Precio de costo para el negocio. Opcional.</summary>
    public decimal? Costo { get; set; }

    /// <summary>Precio de venta al público. Obligatorio.</summary>
    public decimal PrecioVenta { get; set; }

    /// <summary>Porcentaje de descuento propio del producto (ej: 10 = 10%).</summary>
    public decimal? Descuento { get; set; }

    public int Stock { get; set; } = 0;

    public bool Activo { get; set; } = true;
    public DateTime FechaCreacion { get; set; }
    public DateTime? FechaModificacion { get; set; }

    // --- Propiedades de navegación ---
    public Categoria Categoria { get; set; } = null!;
    public Proveedor? Proveedor { get; set; }
    public ICollection<DetalleVenta> DetallesVenta { get; set; } = new List<DetalleVenta>();
    public ICollection<DetalleCompra> DetallesCompra { get; set; } = new List<DetalleCompra>();
}
