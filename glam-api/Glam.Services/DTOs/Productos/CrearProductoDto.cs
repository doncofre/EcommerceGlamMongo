using System.ComponentModel.DataAnnotations;

namespace Glam.Services.DTOs.Productos;

public class CrearProductoDto
{
    [Range(1, int.MaxValue, ErrorMessage = "La categoría es obligatoria.")]
    public int CategoriaId { get; set; }
    public int? ProveedorId { get; set; }
    [StringLength(200, ErrorMessage = "El nombre no puede superar 200 caracteres.")]
    public string? Nombre { get; set; }
    [StringLength(100, ErrorMessage = "La marca no puede superar 100 caracteres.")]
    public string? Marca { get; set; }
    public string? CodigoBarra { get; set; }
    public string? Variante { get; set; }
    public string? Descripcion { get; set; }
    public string? ImagenUrl { get; set; }
    [Range(0, 999999999, ErrorMessage = "El costo no puede ser negativo.")]
    public decimal? Costo { get; set; }
    [Range(0.01, 999999999, ErrorMessage = "El precio de venta debe ser mayor a 0.")]
    public decimal PrecioVenta { get; set; }
    [Range(0, 100, ErrorMessage = "El descuento debe estar entre 0 y 100.")]
    public decimal? Descuento { get; set; }
    [Range(0, int.MaxValue, ErrorMessage = "El stock no puede ser negativo.")]
    public int Stock { get; set; } = 0;
}

public class ActualizarProductoDto : CrearProductoDto
{
    // Hereda todos los campos de CrearProductoDto.
    // Se puede extender con campos adicionales de actualización si se necesitan.
}

/// <summary>Body para PATCH /api/productos/{id}/stock</summary>
public class AjustarStockDto
{
    public int NuevoStock { get; set; }
}

/// <summary>Body para PATCH /api/productos/{id}/precio</summary>
public class ActualizarPrecioDto
{
    public decimal NuevoPrecio { get; set; }
}
