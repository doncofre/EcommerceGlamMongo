using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Glam.Services.DTOs.Productos;

/// <summary>DTO de lectura para categorías (con subcategorías anidadas).</summary>
public class CategoriaDto
{
    public int Id { get; set; }
    public string Nombre { get; set; } = null!;

    /// <summary>Descripción interna. Solo se envía a usuarios con rol admin (para el resto se omite).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Descripcion { get; set; }

    public int? CategoriaPadreId { get; set; }
    public bool Activo { get; set; }
    public List<CategoriaDto> Subcategorias { get; set; } = new();
}

/// <summary>DTO para crear una categoría (raíz o subcategoría).</summary>
public class CrearCategoriaDto
{
    [Required(ErrorMessage = "El nombre de la categoría es obligatorio.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "El nombre debe tener entre 2 y 100 caracteres.")]
    public string Nombre { get; set; } = null!;

    /// <summary>Descripción interna (opcional, solo visible para el admin).</summary>
    [StringLength(500, ErrorMessage = "La descripción no puede superar los 500 caracteres.")]
    public string? Descripcion { get; set; }

    public int? CategoriaPadreId { get; set; }
}

/// <summary>DTO para actualizar el nombre y la descripción de una categoría.</summary>
public class ActualizarCategoriaDto
{
    [Required(ErrorMessage = "El nombre de la categoría es obligatorio.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "El nombre debe tener entre 2 y 100 caracteres.")]
    public string Nombre { get; set; } = null!;

    /// <summary>Descripción interna (opcional, solo visible para el admin).</summary>
    [StringLength(500, ErrorMessage = "La descripción no puede superar los 500 caracteres.")]
    public string? Descripcion { get; set; }
}

/// <summary>DTO paginado para el listado de productos del catálogo.</summary>
public class PaginaProductosDto
{
    public List<ProductoListadoDto> Items { get; set; } = new();
    public int TotalItems { get; set; }
    public int Pagina { get; set; }
    public int PorPagina { get; set; }
    public int TotalPaginas { get; set; }
}
