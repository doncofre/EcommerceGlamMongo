using Glam.Data.Entities;

namespace Glam.Data.Repositories.Interfaces;

public interface IPagoRepository : IBaseRepository<Pago>
{
    /// <summary>Busca un pago por el ID de transacción externo (ej: el ID de Mercado Pago).</summary>
    Task<Pago?> GetPorTransaccionExternaAsync(string transaccionId);

    /// <summary>Obtiene todos los pagos de una venta.</summary>
    Task<IEnumerable<Pago>> GetPorVentaAsync(int ventaId);
}
