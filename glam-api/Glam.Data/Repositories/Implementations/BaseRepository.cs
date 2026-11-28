using Glam.Data.Context;
using Glam.Data.Repositories.Interfaces;
using MongoDB.Driver;

namespace Glam.Data.Repositories.Implementations;

/// <summary>
/// Implementación genérica del repositorio base sobre MongoDB.
/// Contiene las operaciones CRUD comunes para cualquier entidad.
/// Los repositorios específicos heredan de esta clase y agregan sus propios métodos.
///
/// Igual que con EF Core, Add/Update/Delete quedan pendientes hasta que se llama
/// a IUnitOfWork.SaveChangesAsync().
/// </summary>
public class BaseRepository<T> : IBaseRepository<T> where T : class
{
    // El contexto mantiene el seguimiento de cambios y la conexión a MongoDB
    protected readonly GlamDbContext _context;

    // Colección específica de esta entidad
    protected readonly MongoSet<T> _set;

    public BaseRepository(GlamDbContext context, MongoSet<T> set)
    {
        _context = context;
        _set = set;
    }

    public virtual async Task<T?> GetByIdAsync(int id)
    {
        return await _set.FindAsync(id);
    }

    public virtual async Task<IEnumerable<T>> GetAllAsync()
    {
        return await _set.ToListAsync();
    }

    public Task AddAsync(T entity)
    {
        _set.Add(entity);
        return Task.CompletedTask;
    }

    public void Update(T entity)
    {
        _set.Update(entity);
    }

    public void Delete(T entity)
    {
        _set.Remove(entity);
    }

    public async Task<bool> ExistsAsync(int id)
    {
        return await _set.FindAsync(id) != null;
    }
}
