using Glam.Data.Entities;

namespace Glam.Security.JWT;

/// <summary>
/// Servicio para generar y validar tokens JWT y refresh tokens.
/// </summary>
public interface IJwtService
{
    /// <summary>
    /// Genera un token JWT para el usuario dado.
    /// El token contiene el Id, email y tipo de usuario como claims.
    /// </summary>
    string GenerarToken(Usuario usuario);

    /// <summary>
    /// Genera un refresh token aleatorio y único.
    /// Se guarda en la base de datos y se usa para renovar el JWT sin hacer login nuevamente.
    /// </summary>
    string GenerarRefreshToken();

    /// <summary>
    /// Valida que un JWT sea correcto (firma válida, no expirado, etc.).
    /// Devuelve el Id del usuario si es válido, o null si no lo es.
    /// </summary>
    int? ValidarToken(string token);
}
