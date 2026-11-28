using Glam.Data.Entities;

namespace Glam.Data.Repositories.Interfaces;

public interface ICuponRepository : IBaseRepository<Cupon>
{
    /// <summary>Busca un cupón por su código. Devuelve null si no existe o está inactivo.</summary>
    Task<Cupon?> GetPorCodigoAsync(string codigo);

    /// <summary>Verifica si un cupón es válido: activo, vigente y con usos disponibles.</summary>
    Task<bool> EsValidoAsync(string codigo, DateTime fecha);
}
