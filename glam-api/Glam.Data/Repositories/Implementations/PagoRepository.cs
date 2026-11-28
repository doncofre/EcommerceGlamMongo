using Glam.Data.Context;
using Glam.Data.Entities;
using Glam.Data.Repositories.Interfaces;
using MongoDB.Driver;

namespace Glam.Data.Repositories.Implementations;

public class PagoRepository : BaseRepository<Pago>, IPagoRepository
{
    public PagoRepository(GlamDbContext context) : base(context, context.Pagos) { }

    public async Task<Pago?> GetPorTransaccionExternaAsync(string transaccionId)
    {
        var pago = await _set.FirstOrDefaultAsync(p => p.TransaccionExternaId == transaccionId);
        if (pago == null) return null;

        pago.Venta = (await _context.Ventas.FindAsync(pago.VentaId))!;
        return pago;
    }

    public async Task<IEnumerable<Pago>> GetPorVentaAsync(int ventaId)
    {
        var pagos = await _set.ToListAsync(p => p.VentaId == ventaId);
        if (pagos.Count == 0) return pagos;

        var metodos = await Navegacion.TodosAsync(_context.MetodosPago, m => m.Id);
        var estados = await Navegacion.TodosAsync(_context.TiposEstadoPago, e => e.Id);
        foreach (var p in pagos)
        {
            p.MetodoPago = metodos.Buscar(p.MetodoPagoId)!;
            p.EstadoPago = estados.Buscar(p.EstadoPagoId)!;
        }
        return pagos;
    }
}
