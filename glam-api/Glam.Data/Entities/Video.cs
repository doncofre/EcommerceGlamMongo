namespace Glam.Data.Entities;

/// <summary>
/// Representa un video tutorial perteneciente a un curso.
/// La URL del video apunta a un servicio externo (Vimeo o Cloudflare Stream)
/// para evitar el costo de almacenamiento y ancho de banda en nuestros servidores.
/// </summary>
public class Video
{
    public int Id { get; set; }
    public int CursoId { get; set; }
    public string Titulo { get; set; } = null!;
    public string? Descripcion { get; set; }

    /// <summary>URL del video en el servicio externo (Vimeo, Cloudflare Stream, etc.).</summary>
    public string VideoUrl { get; set; } = null!;

    /// <summary>Posición del video dentro del curso (para mostrarlos en orden).</summary>
    public int Orden { get; set; }

    public int? DuracionMinutos { get; set; }

    // --- Propiedades de navegación ---
    public Curso Curso { get; set; } = null!;
}
