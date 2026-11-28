using Glam.Data.Entities;

namespace Glam.Data.Repositories.Interfaces;

public interface ICursoRepository : IBaseRepository<Curso>
{
    /// <summary>Obtiene un curso con sus videos ordenados.</summary>
    Task<Curso?> GetByIdConVideosAsync(int id);

    /// <summary>Verifica si un usuario ya compró un curso específico.</summary>
    Task<bool> UsuarioTieneAccesoAsync(int usuarioId, int cursoId);

    /// <summary>Obtiene todos los cursos que compró un usuario.</summary>
    Task<IEnumerable<Curso>> GetCursosDeUsuarioAsync(int usuarioId);
}
