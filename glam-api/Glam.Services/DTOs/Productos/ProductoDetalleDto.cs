namespace Glam.Services.DTOs.Productos;

/// <summary>DTO con todos los datos de un producto (para la pantalla de detalle y edición).</summary>
public class ProductoDetalleDto
{
    public int Id { get; set; }
    public int CategoriaId { get; set; }
    public string Categoria { get; set; } = null!;
    public int? ProveedorId { get; set; }
    public string? Proveedor { get; set; }
    public string? Nombre { get; set; }
    public string? Marca { get; set; }
    public string? CodigoBarra { get; set; }
    public string? Variante { get; set; }
    public string? Descripcion { get; set; }
    public string? ImagenUrl { get; set; }
    public decimal? Costo { get; set; }
    public decimal PrecioVenta { get; set; }
    public decimal? Descuento { get; set; }
    public int Stock { get; set; }
    public bool Activo { get; set; }
    public DateTime FechaCreacion { get; set; }
    public DateTime? FechaModificacion { get; set; }
}
