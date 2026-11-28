namespace Glam.Data.Repositories.Interfaces;

/// <summary>
/// Unit of Work: agrupa múltiples operaciones de repositorios en una sola transacción.
/// Se llama a SaveChangesAsync() al final para confirmar todos los cambios juntos.
/// Si algo falla antes del Save, ningún cambio se guarda en la base de datos.
/// </summary>
public interface IUnitOfWork : IDisposable
{
    IProductoRepository Productos { get; }
    IUsuarioRepository Usuarios { get; }
    IVentaRepository Ventas { get; }
    ICategoriaRepository Categorias { get; }
    IProveedorRepository Proveedores { get; }
    ICursoRepository Cursos { get; }
    ICompraRepository Compras { get; }
    IDescuentoRepository Descuentos { get; }
    ICuponRepository Cupones { get; }
    IPagoRepository Pagos { get; }
    IEnvioRepository Envios { get; }
    IAuditLogRepository AuditLogs { get; }
    IRefreshTokenRepository RefreshTokens { get; }

    /// <summary>Guarda todos los cambios pendientes en la base de datos.</summary>
    Task<int> SaveChangesAsync();
}
