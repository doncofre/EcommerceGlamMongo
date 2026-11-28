namespace Glam.Data.Entities;

/// <summary>
/// Tabla de acceso que vincula usuarios con los cursos que compraron.
/// Si existe un registro aquí para un usuario y un curso, ese usuario puede ver los videos.
/// </summary>
public class UsuarioCurso
{
    public int Id { get; set; }
    public int UsuarioId { get; set; }
    public int CursoId { get; set; }
    public DateTime FechaCompra { get; set; }

    /// <summary>Pago que desbloqueó el acceso a este curso.</summary>
    public int? PagoId { get; set; }

    // --- Propiedades de navegación ---
    public Usuario Usuario { get; set; } = null!;
    public Curso Curso { get; set; } = null!;
    public Pago? Pago { get; set; }
}
