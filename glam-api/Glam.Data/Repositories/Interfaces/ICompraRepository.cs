using Glam.Data.Entities;

namespace Glam.Data.Repositories.Interfaces;

public interface ICompraRepository : IBaseRepository<Compra>
{
    /// <summary>Obtiene una compra con todos sus detalles y productos cargados.</summary>
    Task<Compra?> GetByIdConDetallesAsync(int id);

    /// <summary>Obtiene el historial de compras dentro de un rango de fechas.</summary>
    Task<IEnumerable<Compra>> GetPorPeriodoAsync(DateTime desde, DateTime hasta);
}
