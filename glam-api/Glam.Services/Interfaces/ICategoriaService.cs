using Glam.Services.DTOs.Productos;

namespace Glam.Services.Interfaces;

public interface ICategoriaService
{
    /// <summary>Devuelve todas las categorías activas (solo raíz con sus subcategorías).</summary>
    Task<IEnumerable<CategoriaDto>> GetTodasAsync();

    /// <summary>Devuelve una categoría por Id con sus subcategorías.</summary>
    Task<CategoriaDto?> GetByIdAsync(int id);

    /// <summary>Crea una nueva categoría (puede ser raíz o subcategoría).</summary>
    Task<CategoriaDto> CrearAsync(CrearCategoriaDto dto);

    /// <summary>Actualiza el nombre de una categoría.</summary>
    Task<CategoriaDto> ActualizarAsync(int id, string nombre, string? descripcion);

    /// <summary>Elimina una categoría (solo si no tiene productos asociados).</summary>
    Task EliminarAsync(int id);
}
