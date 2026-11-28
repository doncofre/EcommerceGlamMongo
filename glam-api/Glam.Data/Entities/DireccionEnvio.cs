namespace Glam.Data.Entities;

/// <summary>
/// Dirección de envío asociada a un usuario registrado.
/// Un usuario puede tener múltiples direcciones; solo una puede ser la principal.
/// </summary>
public class DireccionEnvio
{
    public int Id { get; set; }
    public int UsuarioId { get; set; }
    public string Provincia { get; set; } = null!;
    public string Ciudad { get; set; } = null!;
    public string Calle { get; set; } = null!;

    /// <summary>Número de piso, departamento u otra referencia adicional.</summary>
    public string? Piso { get; set; }

    public string CodigoPostal { get; set; } = null!;

    /// <summary>Indica si esta es la dirección principal del usuario.</summary>
    public bool EsPrincipal { get; set; } = false;

    public bool Activo { get; set; } = true;

    // --- Propiedades de navegación ---
    public Usuario Usuario { get; set; } = null!;
    public ICollection<Envio> Envios { get; set; } = new List<Envio>();
}
