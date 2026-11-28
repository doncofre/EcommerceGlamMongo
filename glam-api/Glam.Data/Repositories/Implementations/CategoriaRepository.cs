using Glam.Data.Context;
using Glam.Data.Entities;
using Glam.Data.Repositories.Interfaces;
using MongoDB.Driver;

namespace Glam.Data.Repositories.Implementations;

public class CategoriaRepository : BaseRepository<Categoria>, ICategoriaRepository
{
    public CategoriaRepository(GlamDbContext context) : base(context, context.Categorias) { }

    /// <summary>
    /// Devuelve el árbol completo de categorías: las categorías raíz activas,
    /// cada una con sus subcategorías anidadas a cualquier profundidad.
    /// </summary>
    public async Task<IEnumerable<Categoria>> GetCategoriasRaizAsync()
    {
        // Cargamos todas las categorías en memoria (son pocas) y armamos el árbol
        // asignando a cada una sus hijas, sin importar la profundidad (1 nivel, 2, 3...).
        var todas = await _set.ToListAsync(q => q.SortBy(c => c.Nombre));
        var hijasPorPadre = todas
            .Where(c => c.CategoriaPadreId != null)
            .ToLookup(c => c.CategoriaPadreId!.Value);

        foreach (var c in todas)
        {
            c.Subcategorias = hijasPorPadre[c.Id].ToList();
            foreach (var hija in c.Subcategorias) hija.CategoriaPadre = c;
        }

        return todas.Where(c => c.Activo && c.CategoriaPadreId == null).ToList();
    }

    public async Task<Categoria?> GetByIdConSubcategoriasAsync(int id)
    {
        var categoria = await _set.FindAsync(id);
        if (categoria == null) return null;

        categoria.Subcategorias = await _set.ToListAsync(c => c.CategoriaPadreId == id, q => q.SortBy(c => c.Nombre));
        return categoria;
    }
}
