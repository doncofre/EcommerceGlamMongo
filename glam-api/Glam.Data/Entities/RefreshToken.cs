namespace Glam.Data.Entities;

/// <summary>
/// Token de refresco para mantener la sesión del usuario activa sin requerir
/// que ingrese sus credenciales nuevamente. Funciona junto con el JWT.
///
/// Flujo: el JWT tiene vida corta (ej: 15 min), el RefreshToken tiene vida larga (ej: 7 días).
/// Cuando el JWT expira, se usa el RefreshToken para obtener un nuevo JWT sin hacer login.
/// </summary>
public class RefreshToken
{
    public int Id { get; set; }
    public int UsuarioId { get; set; }

    /// <summary>Token aleatorio y único generado al hacer login.</summary>
    public string Token { get; set; } = null!;

    public DateTime FechaExpiracion { get; set; }

    /// <summary>True si este token ya fue usado para generar un nuevo JWT.</summary>
    public bool Usado { get; set; } = false;

    /// <summary>True si este token fue revocado manualmente (ej: al cerrar sesión).</summary>
    public bool Revocado { get; set; } = false;

    public DateTime FechaCreacion { get; set; }

    // --- Propiedades de navegación ---
    public Usuario Usuario { get; set; } = null!;
}
