namespace Glam.Data.Entities;

/// <summary>
/// Representa un curso de capacitación (ej: "Curso de Soft Gel").
/// El precio es por el curso completo, no por video individual.
/// Los usuarios deben pagar el curso para desbloquear todos sus videos.
/// </summary>
public class Curso
{
    public int Id { get; set; }
    public string Nombre { get; set; } = null!;
    public string? Descripcion { get; set; }
    public decimal Precio { get; set; }
    public string? ImagenUrl { get; set; }
    public bool Activo { get; set; } = true;

    // --- Propiedades de navegación ---
    public ICollection<Video> Videos { get; set; } = new List<Video>();
    public ICollection<UsuarioCurso> UsuariosCurso { get; set; } = new List<UsuarioCurso>();
    public ICollection<Descuento> Descuentos { get; set; } = new List<Descuento>();
}
