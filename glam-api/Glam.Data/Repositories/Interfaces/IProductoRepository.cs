using Glam.Data.Entities;

namespace Glam.Data.Repositories.Interfaces;

/// <summary>
/// Repositorio de productos con operaciones específicas de búsqueda y filtrado.
/// </summary>
public interface IProductoRepository : IBaseRepository<Producto>
{
    /// <summary>
    /// Búsqueda flexible: busca por nombre, marca, categoría, Id o código de barras.
    /// Pensado para el buscador rápido en la interfaz de administración.
    /// </summary>
    Task<IEnumerable<Producto>> BuscarAsync(string termino);

    /// <summary>Obtiene todos los productos de una categoría (incluyendo subcategorías).</summary>
    Task<IEnumerable<Producto>> GetPorCategoriaAsync(int categoriaId);

    /// <summary>Busca un producto por su código de barras.</summary>
    Task<Producto?> GetPorCodigoBarraAsync(string codigoBarra);

    /// <summary>Obtiene productos con sus relaciones cargadas (categoría, proveedor).</summary>
    Task<Producto?> GetByIdConDetallesAsync(int id);

    /// <summary>Unidades vendidas por producto (excluye ventas canceladas y reembolsadas).</summary>
    Task<Dictionary<int, int>> GetCantidadesVendidasAsync();

    /// <summary>Todos los productos con su categoría cargada (para listados).</summary>
    Task<IEnumerable<Producto>> GetAllConCategoriaAsync();
}
