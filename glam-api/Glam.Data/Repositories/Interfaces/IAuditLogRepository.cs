using Glam.Data.Entities;

namespace Glam.Data.Repositories.Interfaces;

public interface IAuditLogRepository
{
    /// <summary>
    /// Registra una acción en el log de auditoría.
    /// Nota: AuditLog usa long (bigint) como Id, por eso no hereda de IBaseRepository.
    /// </summary>
    Task RegistrarAsync(AuditLog log);

    /// <summary>Obtiene los logs de una entidad específica (ej: todos los cambios de un producto).</summary>
    Task<IEnumerable<AuditLog>> GetPorEntidadAsync(string entidad, int entidadId);
}
