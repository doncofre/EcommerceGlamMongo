using Glam.Data.Context;
using Glam.Data.Entities;
using Glam.Data.Repositories.Interfaces;
using MongoDB.Driver;

namespace Glam.Data.Repositories.Implementations;

/// <summary>
/// Repositorio de compras a proveedores.
/// Los detalles de cada compra se guardan embebidos en el mismo documento.
/// </summary>
public class CompraRepository : BaseRepository<Compra>, ICompraRepository
{
    public CompraRepository(GlamDbContext context) : base(context, context.Compras) { }

    public async Task<Compra?> GetByIdConDetallesAsync(int id)
    {
        var compra = await _set.FindAsync(id);
        if (compra == null) return null;

        var productos = await Navegacion.PorIdsAsync(_context.Productos, compra.Detalles.Select(d => d.ProductoId), p => p.Id);
        foreach (var d in compra.Detalles)
        {
            d.Compra = compra;
            d.Producto = productos.Buscar(d.ProductoId)!;
        }

        await CargarProveedorYUsuarioAsync(new List<Compra> { compra });
        return compra;
    }

    public async Task<IEnumerable<Compra>> GetPorPeriodoAsync(DateTime desde, DateTime hasta)
    {
        // Los detalles vienen embebidos (se usan para mostrar la cantidad de productos en el listado)
        var compras = await _set.ToListAsync(c => c.FechaCompra >= desde && c.FechaCompra <= hasta,
            q => q.SortByDescending(c => c.FechaCompra));
        await CargarProveedorYUsuarioAsync(compras);
        return compras;
    }

    private async Task CargarProveedorYUsuarioAsync(List<Compra> compras)
    {
        var proveedores = await Navegacion.PorIdsAsync(_context.Proveedores, compras.Select(c => c.ProveedorId), p => p.Id);
        var usuarios = await Navegacion.PorIdsAsync(_context.Usuarios, compras.Select(c => c.UsuarioRegistroId), u => u.Id);
        foreach (var c in compras)
        {
            c.Proveedor = proveedores.Buscar(c.ProveedorId);
            c.UsuarioRegistro = usuarios.Buscar(c.UsuarioRegistroId)!;
        }
    }
}
