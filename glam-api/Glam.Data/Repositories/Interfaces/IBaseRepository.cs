namespace Glam.Data.Repositories.Interfaces;

/// <summary>
/// Interfaz genérica con las operaciones básicas de acceso a datos.
/// Todos los repositorios específicos extienden de esta interfaz.
/// T es la entidad (ej: Producto, Venta, Usuario).
/// </summary>
public interface IBaseRepository<T> where T : class
{
    /// <summary>Obtiene un registro por su Id. Devuelve null si no existe.</summary>
    Task<T?> GetByIdAsync(int id);

    /// <summary>Obtiene todos los registros activos.</summary>
    Task<IEnumerable<T>> GetAllAsync();

    /// <summary>Agrega un nuevo registro a la base de datos.</summary>
    Task AddAsync(T entity);

    /// <summary>Marca un registro como modificado para que EF lo actualice.</summary>
    void Update(T entity);

    /// <summary>Elimina un registro de la base de datos.</summary>
    void Delete(T entity);

    /// <summary>Verifica si existe un registro con el Id dado.</summary>
    Task<bool> ExistsAsync(int id);
}
