using Glam.Data.Entities;

namespace Glam.Data.Repositories.Interfaces;

public interface IVentaRepository : IBaseRepository<Venta>
{
    /// <summary>Obtiene una venta con todos sus detalles, pagos y envío cargados.</summary>
    Task<Venta?> GetByIdConDetallesAsync(int id);

    /// <summary>Obtiene el historial de ventas de un usuario específico.</summary>
    Task<IEnumerable<Venta>> GetPorUsuarioAsync(int usuarioId);

    /// <summary>Obtiene ventas dentro de un rango de fechas.</summary>
    Task<IEnumerable<Venta>> GetPorPeriodoAsync(DateTime desde, DateTime hasta);

    /// <summary>Obtiene las ventas más recientes para el panel de administración.</summary>
    Task<IEnumerable<Venta>> GetUltimasVentasAsync(int cantidad);
}
