using Glam.Services.DTOs.Cursos;

namespace Glam.Services.Interfaces;

public interface ICursoService
{
    /// <summary>Obtiene todos los cursos (vista pública: solo activos, sin videos).</summary>
    Task<IEnumerable<CursoPublicoDto>> GetTodosPublicoAsync();

    /// <summary>Obtiene todos los cursos incluyendo inactivos (solo admin/empleado).</summary>
    Task<IEnumerable<CursoDetalleDto>> GetTodosAdminAsync();

    /// <summary>
    /// Obtiene un curso con sus videos. Solo si el usuario tiene acceso.
    /// Si el usuario no tiene acceso, devuelve el curso sin las URLs de los videos.
    /// </summary>
    Task<CursoDetalleDto?> GetByIdAsync(int id, int? usuarioId);

    Task<IEnumerable<CursoDetalleDto>> GetCursosDeUsuarioAsync(int usuarioId);
    Task<CursoDetalleDto> CrearAsync(CrearCursoDto dto);
    Task<CursoDetalleDto> ActualizarAsync(int id, CrearCursoDto dto);
    Task EliminarAsync(int id);

    /// <summary>Registra la compra de un curso y habilita el acceso al usuario.</summary>
    Task HabilitarAccesoAsync(int usuarioId, int cursoId, int pagoId);
}
