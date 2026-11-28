using Glam.Data.Context;
using Glam.Data.Entities;
using Glam.Data.Repositories.Interfaces;
using MongoDB.Driver;

namespace Glam.Data.Repositories.Implementations;

public class CuponRepository : BaseRepository<Cupon>, ICuponRepository
{
    public CuponRepository(GlamDbContext context) : base(context, context.Cupones) { }

    public async Task<Cupon?> GetPorCodigoAsync(string codigo)
    {
        var codigoNormalizado = codigo.ToUpper();
        return await _set.FirstOrDefaultAsync(c => c.Codigo == codigoNormalizado && c.Activo);
    }

    /// <summary>
    /// Un cupón es válido si está activo, dentro de su rango de fechas
    /// y no alcanzó su límite de usos.
    /// </summary>
    public async Task<bool> EsValidoAsync(string codigo, DateTime fecha)
    {
        var cupon = await GetPorCodigoAsync(codigo);
        return cupon != null &&
            (cupon.FechaInicio == null || cupon.FechaInicio <= fecha) &&
            (cupon.FechaFin == null || cupon.FechaFin >= fecha) &&
            (cupon.UsoMaximo == null || cupon.UsoActual < cupon.UsoMaximo);
    }
}
