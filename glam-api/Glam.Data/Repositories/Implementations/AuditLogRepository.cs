using Glam.Data.Context;
using Glam.Data.Entities;
using Glam.Data.Repositories.Interfaces;
using MongoDB.Driver;

namespace Glam.Data.Repositories.Implementations;

public class AuditLogRepository : IAuditLogRepository
{
    private readonly GlamDbContext _context;

    public AuditLogRepository(GlamDbContext context)
    {
        _context = context;
    }

    public async Task RegistrarAsync(AuditLog log)
    {
        _context.AuditLogs.Add(log);
        // Guardamos inmediatamente: el log no debe depender del SaveChanges principal
        // para asegurar que siempre quede registrado, incluso si la operación falla.
        await _context.SaveChangesAsync();
    }

    public async Task<IEnumerable<AuditLog>> GetPorEntidadAsync(string entidad, int entidadId)
    {
        var logs = await _context.AuditLogs.ToListAsync(
            a => a.Entidad == entidad && a.EntidadId == entidadId,
            q => q.SortByDescending(a => a.Fecha));

        var usuarios = await Navegacion.PorIdsAsync(_context.Usuarios, logs.Select(a => a.UsuarioId), u => u.Id);
        foreach (var a in logs)
            a.Usuario = usuarios.Buscar(a.UsuarioId);

        return logs;
    }
}
