namespace Glam.Services.DTOs.Productos;

/// <summary>DTO para mostrar productos en listados, búsquedas y páginas de admin.</summary>
public class ProductoListadoDto
{
    public int Id { get; set; }
    public int CategoriaId { get; set; }
    public string CategoriaNombre { get; set; } = null!;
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
}
