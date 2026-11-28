using Glam.Data.Entities;

namespace Glam.Data.Repositories.Interfaces;

public interface IDescuentoRepository : IBaseRepository<Descuento>
{
    /// <summary>
    /// Obtiene todos los descuentos activos y vigentes a la fecha indicada.
    /// Filtra por fecha de inicio/fin y por estado activo.
    /// </summary>
    Task<IEnumerable<Descuento>> GetDescuentosVigentesAsync(DateTime fecha);

    /// <summary>Obtiene descuentos aplicables a un tipo de usuario específico.</summary>
    Task<IEnumerable<Descuento>> GetPorTipoUsuarioAsync(int tipoUsuarioId, DateTime fecha);

    /// <summary>Obtiene descuentos aplicables a una categoría específica.</summary>
    Task<IEnumerable<Descuento>> GetPorCategoriaAsync(int categoriaId, DateTime fecha);
}
