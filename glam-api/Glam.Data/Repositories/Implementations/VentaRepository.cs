using Glam.Data.Context;
using Glam.Data.Entities;
using Glam.Data.Repositories.Interfaces;
using MongoDB.Driver;

namespace Glam.Data.Repositories.Implementations;

/// <summary>
/// Repositorio de ventas.
/// Los detalles (ítems) de cada venta se guardan embebidos en el mismo documento;
/// pagos y envío viven en sus propias colecciones y se cargan por VentaId.
/// </summary>
public class VentaRepository : BaseRepository<Venta>, IVentaRepository
{
    public VentaRepository(GlamDbContext context) : base(context, context.Ventas) { }

    /// <summary>
    /// Venta completa: detalles con su producto, pagos (método y estado), estado de venta,
    /// usuario, cupón y envío (dirección y estado).
    /// </summary>
    public async Task<Venta?> GetByIdConDetallesAsync(int id)
    {
        var venta = await _set.FindAsync(id);
        if (venta == null) return null;

        // Productos de los detalles
        var productos = await Navegacion.PorIdsAsync(_context.Productos, venta.Detalles.Select(d => d.ProductoId), p => p.Id);
        foreach (var d in venta.Detalles)
        {
            d.Venta = venta;
            d.Producto = productos.Buscar(d.ProductoId);
        }

        // Pagos con método y estado
        var pagos = await _context.Pagos.ToListAsync(p => p.VentaId == id);
        var metodos = await Navegacion.TodosAsync(_context.MetodosPago, m => m.Id);
        var estadosPago = await Navegacion.TodosAsync(_context.TiposEstadoPago, e => e.Id);
        foreach (var p in pagos)
        {
            p.Venta = venta;
            p.MetodoPago = metodos.Buscar(p.MetodoPagoId)!;
            p.EstadoPago = estadosPago.Buscar(p.EstadoPagoId)!;
        }
        venta.Pagos = pagos;

        venta.EstadoVenta = (await _context.TiposEstadoVenta.FindAsync(venta.EstadoVentaId))!;
        venta.Usuario = venta.UsuarioId.HasValue ? await _context.Usuarios.FindAsync(venta.UsuarioId.Value) : null;
        venta.Cupon = venta.CuponId.HasValue ? await _context.Cupones.FindAsync(venta.CuponId.Value) : null;

        // Envío con dirección y estado
        var envio = await _context.Envios.FirstOrDefaultAsync(e => e.VentaId == id);
        if (envio != null)
        {
            envio.Venta = venta;
            envio.DireccionEnvio = (await _context.DireccionesEnvio.FindAsync(envio.DireccionEnvioId))!;
            envio.EstadoEnvio = (await _context.TiposEstadoEnvio.FindAsync(envio.EstadoEnvioId))!;
        }
        venta.Envio = envio;

        return venta;
    }

    public async Task<IEnumerable<Venta>> GetPorUsuarioAsync(int usuarioId)
    {
        var ventas = await _set.ToListAsync(v => v.UsuarioId == usuarioId,
            q => q.SortByDescending(v => v.FechaVenta));
        await CargarEstadosAsync(ventas);
        return ventas;
    }

    public async Task<IEnumerable<Venta>> GetPorPeriodoAsync(DateTime desde, DateTime hasta)
    {
        var ventas = await _set.ToListAsync(v => v.FechaVenta >= desde && v.FechaVenta <= hasta,
            q => q.SortByDescending(v => v.FechaVenta));
        await CargarEstadosAsync(ventas);
        await CargarUsuariosAsync(ventas);
        return ventas;
    }

    public async Task<IEnumerable<Venta>> GetUltimasVentasAsync(int cantidad)
    {
        var ventas = await _set.ToListAsync(Builders<Venta>.Filter.Empty,
            q => q.SortByDescending(v => v.FechaVenta).Limit(cantidad));
        await CargarEstadosAsync(ventas);
        await CargarUsuariosAsync(ventas);
        return ventas;
    }

    private async Task CargarEstadosAsync(List<Venta> ventas)
    {
        if (ventas.Count == 0) return;
        var estados = await Navegacion.TodosAsync(_context.TiposEstadoVenta, e => e.Id);
        foreach (var v in ventas)
            v.EstadoVenta = estados.Buscar(v.EstadoVentaId)!;
    }

    private async Task CargarUsuariosAsync(List<Venta> ventas)
    {
        var usuarios = await Navegacion.PorIdsAsync(_context.Usuarios, ventas.Select(v => v.UsuarioId), u => u.Id);
        foreach (var v in ventas)
            v.Usuario = usuarios.Buscar(v.UsuarioId);
    }
}
