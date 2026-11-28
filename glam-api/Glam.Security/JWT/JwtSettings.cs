namespace Glam.Security.JWT;

/// <summary>
/// Configuración del JWT leída desde appsettings.json.
/// Se inyecta usando IOptions&lt;JwtSettings&gt; donde se necesite.
/// </summary>
public class JwtSettings
{
    /// <summary>Clave secreta para firmar los tokens. Debe ser larga y aleatoria.</summary>
    public string Secret { get; set; } = null!;

    /// <summary>Quién emite el token (generalmente la URL o nombre de la API).</summary>
    public string Issuer { get; set; } = null!;

    /// <summary>Para quién está destinado el token (generalmente el frontend).</summary>
    public string Audience { get; set; } = null!;

    /// <summary>Minutos de vida del token JWT. Recomendado: 15-60 minutos.</summary>
    public int ExpirationMinutes { get; set; } = 30;

    /// <summary>Días de vida del refresh token. Recomendado: 7 días.</summary>
    public int RefreshTokenExpirationDays { get; set; } = 7;
}
