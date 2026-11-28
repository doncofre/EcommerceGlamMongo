using Glam.Data.Context;
using Glam.Data.Entities;
using Glam.Data.Repositories.Interfaces;
using MongoDB.Driver;

namespace Glam.Data.Repositories.Implementations;

public class DescuentoRepository : BaseRepository<Descuento>, IDescuentoRepository
{
    public DescuentoRepository(GlamDbContext context) : base(context, context.Descuentos) { }

    /// <summary>Todos los descuentos con sus datos relacionados (tipo, categoría, curso, etc.).</summary>
    public override async Task<IEnumerable<Descuento>> GetAllAsync()
    {
        var descuentos = await _set.ToListAsync();
        if (descuentos.Count == 0) return descuentos;

        var tipos = await Navegacion.TodosAsync(_context.TiposDescuento, t => t.Id);
        var tiposUsuario = await Navegacion.TodosAsync(_context.TiposUsuario, t => t.Id);
        var metodos = await Navegacion.TodosAsync(_context.MetodosPago, m => m.Id);
        var categorias = await Navegacion.PorIdsAsync(_context.Categorias, descuentos.Select(d => d.CategoriaId), c => c.Id);
        var cursos = await Navegacion.PorIdsAsync(_context.Cursos, descuentos.Select(d => d.CursoId), c => c.Id);

        foreach (var d in descuentos)
        {
            d.TipoDescuento = tipos.Buscar(d.TipoDescuentoId)!;
            d.TipoUsuario = tiposUsuario.Buscar(d.TipoUsuarioId);
            d.MetodoPago = metodos.Buscar(d.MetodoPagoId);
            d.Categoria = categorias.Buscar(d.CategoriaId);
            d.Curso = cursos.Buscar(d.CursoId);
        }
        return descuentos;
    }

    public async Task<IEnumerable<Descuento>> GetDescuentosVigentesAsync(DateTime fecha)
    {
        var descuentos = await _set.ToListAsync(d =>
            d.Activo &&
            (d.FechaInicio == null || d.FechaInicio <= fecha) &&
            (d.FechaFin == null || d.FechaFin >= fecha));

        var tipos = await Navegacion.TodosAsync(_context.TiposDescuento, t => t.Id);
        foreach (var d in descuentos)
            d.TipoDescuento = tipos.Buscar(d.TipoDescuentoId)!;

        return descuentos;
    }

    public async Task<IEnumerable<Descuento>> GetPorTipoUsuarioAsync(int tipoUsuarioId, DateTime fecha)
    {
        return await _set.ToListAsync(d =>
            d.Activo &&
            d.TipoUsuarioId == tipoUsuarioId &&
            (d.FechaInicio == null || d.FechaInicio <= fecha) &&
            (d.FechaFin == null || d.FechaFin >= fecha));
    }

    public async Task<IEnumerable<Descuento>> GetPorCategoriaAsync(int categoriaId, DateTime fecha)
    {
        return await _set.ToListAsync(d =>
            d.Activo &&
            d.CategoriaId == categoriaId &&
            (d.FechaInicio == null || d.FechaInicio <= fecha) &&
            (d.FechaFin == null || d.FechaFin >= fecha));
    }
}
