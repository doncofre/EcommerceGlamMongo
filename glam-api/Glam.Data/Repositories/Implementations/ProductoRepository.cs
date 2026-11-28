using System.Text.RegularExpressions;
using Glam.Data.Context;
using Glam.Data.Entities;
using Glam.Data.Repositories.Interfaces;
using MongoDB.Bson;
using MongoDB.Driver;

namespace Glam.Data.Repositories.Implementations;

public class ProductoRepository : BaseRepository<Producto>, IProductoRepository
{
    public ProductoRepository(GlamDbContext context) : base(context, context.Productos) { }

    /// <summary>
    /// Todos los productos (activos e inactivos) con su categoría.
    /// Solo lectura: no quedan seguidos por el contexto (equivalente a AsNoTracking).
    /// </summary>
    public async Task<IEnumerable<Producto>> GetAllConCategoriaAsync()
    {
        var productos = await _set.Collection.Find(Builders<Producto>.Filter.Empty).ToListAsync();
        var categoriaIds = productos.Select(p => p.CategoriaId).Distinct().ToList();
        var categorias = (await _context.Categorias.Collection
                .Find(Builders<Categoria>.Filter.In(c => c.Id, categoriaIds)).ToListAsync())
            .ToDictionary(c => c.Id);

        foreach (var p in productos)
            p.Categoria = categorias.GetValueOrDefault(p.CategoriaId)!;

        return productos;
    }

    /// <summary>
    /// Cantidad total vendida por producto, sin contar ventas canceladas ni reembolsadas.
    /// Clave: ProductoId. Valor: unidades vendidas.
    /// </summary>
    public async Task<Dictionary<int, int>> GetCantidadesVendidasAsync()
    {
        // 3 = Cancelada, 4 = Reembolsada (ver seed de TipoEstadoVenta)
        var detallesPorVenta = await _context.Ventas.Collection
            .Find(v => v.EstadoVentaId != 3 && v.EstadoVentaId != 4)
            .Project(v => v.Detalles)
            .ToListAsync();

        return detallesPorVenta
            .SelectMany(d => d)
            .Where(d => d.ProductoId != null)
            .GroupBy(d => d.ProductoId!.Value)
            .ToDictionary(g => g.Key, g => g.Sum(d => d.Cantidad));
    }

    /// <summary>
    /// Búsqueda flexible por múltiples campos.
    /// Permite buscar por id (si el término es un número), nombre, marca, categoría o código de barras.
    /// No distingue mayúsculas/minúsculas (igual que SQL Server).
    /// </summary>
    public async Task<IEnumerable<Producto>> BuscarAsync(string termino)
    {
        var f = Builders<Producto>.Filter;
        var filtros = new List<FilterDefinition<Producto>> { f.Eq(p => p.Activo, true) };

        // Cada palabra debe aparecer en algún campo (ej: "esmalte city girl").
        // Si la búsqueda es un número exacto, también matchea por Id.
        var esId = int.TryParse(termino, out int id);
        var palabras = termino.Split(' ', StringSplitOptions.RemoveEmptyEntries);

        foreach (var palabra in palabras)
        {
            var regex = new BsonRegularExpression(Regex.Escape(palabra), "i");

            // Categorías cuyo nombre contiene la palabra
            var categoriaIds = await _context.Categorias.Collection
                .Find(Builders<Categoria>.Filter.Regex(c => c.Nombre, regex))
                .Project(c => c.Id)
                .ToListAsync();

            var alternativas = new List<FilterDefinition<Producto>>
            {
                f.Regex(p => p.Nombre, regex),
                f.Regex(p => p.Marca, regex),
                f.Regex(p => p.CodigoBarra, regex),
                f.Regex(p => p.Variante, regex),
                f.Regex(p => p.Descripcion, regex),
            };
            if (categoriaIds.Count > 0) alternativas.Add(f.In(p => p.CategoriaId, categoriaIds));
            if (esId) alternativas.Add(f.Eq(p => p.Id, id));

            filtros.Add(f.Or(alternativas));
        }

        // Limitar a 50 resultados para rendimiento
        var productos = await _set.ToListAsync(f.And(filtros), q => q.Limit(50));
        await CargarCategoriasAsync(productos);
        return productos;
    }

    public async Task<IEnumerable<Producto>> GetPorCategoriaAsync(int categoriaId)
    {
        var productos = await _set.ToListAsync(p => p.CategoriaId == categoriaId && p.Activo);
        await CargarCategoriasAsync(productos);
        return productos;
    }

    public async Task<Producto?> GetPorCodigoBarraAsync(string codigoBarra)
    {
        var producto = await _set.FirstOrDefaultAsync(p => p.CodigoBarra == codigoBarra && p.Activo);
        if (producto != null) await CargarCategoriasAsync(new[] { producto });
        return producto;
    }

    /// <summary>Producto con su categoría y proveedor.</summary>
    public async Task<Producto?> GetByIdConDetallesAsync(int id)
    {
        var producto = await _set.FindAsync(id);
        if (producto == null) return null;

        producto.Categoria = (await _context.Categorias.FindAsync(producto.CategoriaId))!;
        producto.Proveedor = producto.ProveedorId.HasValue
            ? await _context.Proveedores.FindAsync(producto.ProveedorId.Value)
            : null;
        return producto;
    }

    private async Task CargarCategoriasAsync(IEnumerable<Producto> productos)
    {
        var lista = productos.ToList();
        var categorias = await Navegacion.PorIdsAsync(_context.Categorias, lista.Select(p => p.CategoriaId), c => c.Id);
        foreach (var p in lista)
            p.Categoria = categorias.GetValueOrDefault(p.CategoriaId)!;
    }
}
