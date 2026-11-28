using Glam.Data.Context;
using Glam.Data.Entities;
using Glam.Data.Repositories.Interfaces;
using MongoDB.Driver;

namespace Glam.Data.Repositories.Implementations;

public class EnvioRepository : BaseRepository<Envio>, IEnvioRepository
{
    public EnvioRepository(GlamDbContext context) : base(context, context.Envios) { }

    public async Task<Envio?> GetPorVentaAsync(int ventaId)
    {
        var envio = await _set.FirstOrDefaultAsync(e => e.VentaId == ventaId);
        if (envio == null) return null;

        envio.EstadoEnvio = (await _context.TiposEstadoEnvio.FindAsync(envio.EstadoEnvioId))!;
        envio.DireccionEnvio = (await _context.DireccionesEnvio.FindAsync(envio.DireccionEnvioId))!;
        return envio;
    }
}
