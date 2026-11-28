using System.ComponentModel.DataAnnotations;

namespace Glam.Services.DTOs.Cursos;

/// <summary>Vista pública de un curso (sin URLs de video).</summary>
public class CursoPublicoDto
{
    public int Id { get; set; }
    public string Nombre { get; set; } = null!;
    public string? Descripcion { get; set; }
    public decimal Precio { get; set; }
    public string? ImagenUrl { get; set; }
    public int CantidadVideos { get; set; }
}

/// <summary>Vista completa de un curso (con videos, si el usuario tiene acceso).</summary>
public class CursoDetalleDto : CursoPublicoDto
{
    public bool TieneAcceso { get; set; }
    public List<VideoDto> Videos { get; set; } = new();
}

public class VideoDto
{
    public int Id { get; set; }
    public string Titulo { get; set; } = null!;
    public string? Descripcion { get; set; }
    public int Orden { get; set; }
    public int? DuracionMinutos { get; set; }

    /// <summary>Solo se devuelve si el usuario tiene acceso al curso.</summary>
    public string? VideoUrl { get; set; }
}

public class CrearCursoDto
{
    [Required(ErrorMessage = "El nombre del curso es obligatorio.")]
    [StringLength(200, MinimumLength = 3, ErrorMessage = "El nombre debe tener entre 3 y 200 caracteres.")]
    public string Nombre { get; set; } = null!;
    public string? Descripcion { get; set; }
    [Range(0, 999999999, ErrorMessage = "El precio no puede ser negativo.")]
    public decimal Precio { get; set; }
    public string? ImagenUrl { get; set; }
    public List<CrearVideoDto> Videos { get; set; } = new();
}

public class CrearVideoDto
{
    [Required(ErrorMessage = "El título del video es obligatorio.")]
    public string Titulo { get; set; } = null!;
    public string? Descripcion { get; set; }
    [Required(ErrorMessage = "La URL del video es obligatoria.")]
    public string VideoUrl { get; set; } = null!;
    public int Orden { get; set; }
    public int? DuracionMinutos { get; set; }
}
