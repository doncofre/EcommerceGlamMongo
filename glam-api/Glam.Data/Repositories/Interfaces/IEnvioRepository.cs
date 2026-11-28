using Glam.Data.Entities;

namespace Glam.Data.Repositories.Interfaces;

public interface IEnvioRepository : IBaseRepository<Envio>
{
    /// <summary>Obtiene el envío asociado a una venta.</summary>
    Task<Envio?> GetPorVentaAsync(int ventaId);
}
