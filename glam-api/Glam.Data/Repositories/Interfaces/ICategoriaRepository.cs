using Glam.Data.Entities;

namespace Glam.Data.Repositories.Interfaces;

public interface ICategoriaRepository : IBaseRepository<Categoria>
{
    /// <summary>Obtiene solo las categorías raíz (sin padre) para mostrar el árbol principal.</summary>
    Task<IEnumerable<Categoria>> GetCategoriasRaizAsync();

    /// <summary>Obtiene una categoría con todas sus subcategorías anidadas.</summary>
    Task<Categoria?> GetByIdConSubcategoriasAsync(int id);
}
