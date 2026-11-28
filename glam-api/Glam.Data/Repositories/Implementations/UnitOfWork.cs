using Glam.Data.Context;
using Glam.Data.Repositories.Interfaces;
using MongoDB.Driver;

namespace Glam.Data.Repositories.Implementations;

/// <summary>
/// Implementación del Unit of Work.
/// Centraliza el acceso a todos los repositorios y garantiza que compartan
/// el mismo DbContext (y por ende la misma transacción de base de datos).
///
/// Uso típico en un servicio:
///   await _unitOfWork.Productos.AddAsync(producto);
///   await _unitOfWork.AuditLogs.RegistrarAsync(log);
///   await _unitOfWork.SaveChangesAsync(); // confirma todo junto
/// </summary>
public class UnitOfWork : IUnitOfWork
{
    private readonly GlamDbContext _context;

    // Repositorios cargados de forma lazy (solo se crean cuando se necesitan)
    private IProductoRepository? _productos;
    private IUsuarioRepository? _usuarios;
    private IVentaRepository? _ventas;
    private ICategoriaRepository? _categorias;
    private IProveedorRepository? _proveedores;
    private ICursoRepository? _cursos;
    private ICompraRepository? _compras;
    private IDescuentoRepository? _descuentos;
    private ICuponRepository? _cupones;
    private IPagoRepository? _pagos;
    private IEnvioRepository? _envios;
    private IAuditLogRepository? _auditLogs;
    private IRefreshTokenRepository? _refreshTokens;

    public UnitOfWork(GlamDbContext context)
    {
        _context = context;
    }

    public IProductoRepository Productos =>
        _productos ??= new ProductoRepository(_context);

    public IUsuarioRepository Usuarios =>
        _usuarios ??= new UsuarioRepository(_context);

    public IVentaRepository Ventas =>
        _ventas ??= new VentaRepository(_context);

    public ICategoriaRepository Categorias =>
        _categorias ??= new CategoriaRepository(_context);

    public IProveedorRepository Proveedores =>
        _proveedores ??= new ProveedorRepository(_context);

    public ICursoRepository Cursos =>
        _cursos ??= new CursoRepository(_context);

    public ICompraRepository Compras =>
        _compras ??= new CompraRepository(_context);

    public IDescuentoRepository Descuentos =>
        _descuentos ??= new DescuentoRepository(_context);

    public ICuponRepository Cupones =>
        _cupones ??= new CuponRepository(_context);

    public IPagoRepository Pagos =>
        _pagos ??= new PagoRepository(_context);

    public IEnvioRepository Envios =>
        _envios ??= new EnvioRepository(_context);

    public IAuditLogRepository AuditLogs =>
        _auditLogs ??= new AuditLogRepository(_context);

    public IRefreshTokenRepository RefreshTokens =>
        _refreshTokens ??= new RefreshTokenRepository(_context);

    public async Task<int> SaveChangesAsync()
    {
        return await _context.SaveChangesAsync();
    }

    public void Dispose()
    {
        _context.Dispose();
    }
}
