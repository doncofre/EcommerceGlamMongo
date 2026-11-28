using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Glam.Data.Entities;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Glam.Security.JWT;

/// <summary>
/// Implementación del servicio JWT.
/// Genera tokens firmados con HMAC-SHA256 y los valida.
/// </summary>
public class JwtService : IJwtService
{
    private readonly JwtSettings _settings;

    public JwtService(IOptions<JwtSettings> settings)
    {
        _settings = settings.Value;
    }

    public string GenerarToken(Usuario usuario)
    {
        // Claims: información que viaja dentro del token (no sensible)
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, usuario.Id.ToString()),
            new Claim(ClaimTypes.Email, usuario.Email),
            new Claim(ClaimTypes.Name, $"{usuario.Nombre} {usuario.Apellido}"),
            // Rol de acceso: "admin" o "user"
            new Claim(ClaimTypes.Role, Roles.DeTipoUsuario(usuario.TipoUsuarioId)),
            new Claim("tipoUsuario", usuario.TipoUsuario?.Descripcion ?? string.Empty),
            new Claim("tipoUsuarioId", usuario.TipoUsuarioId.ToString())
        };

        // Clave de firma
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_settings.Secret));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        // Crear el token
        var token = new JwtSecurityToken(
            issuer: _settings.Issuer,
            audience: _settings.Audience,
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(_settings.ExpirationMinutes),
            signingCredentials: credentials
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public string GenerarRefreshToken()
    {
        // Genera 64 bytes aleatorios seguros y los convierte a Base64
        var randomBytes = new byte[64];
        using var rng = RandomNumberGenerator.Create();
        rng.GetBytes(randomBytes);
        return Convert.ToBase64String(randomBytes);
    }

    public int? ValidarToken(string token)
    {
        try
        {
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_settings.Secret));
            var handler = new JwtSecurityTokenHandler();

            handler.ValidateToken(token, new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                ValidIssuer = _settings.Issuer,
                ValidAudience = _settings.Audience,
                IssuerSigningKey = key,
                ClockSkew = TimeSpan.Zero // Sin margen de tolerancia para la expiración
            }, out SecurityToken validatedToken);

            // Extraer el Id del usuario del token validado
            var jwtToken = (JwtSecurityToken)validatedToken;
            var usuarioId = int.Parse(jwtToken.Claims
                .First(c => c.Type == ClaimTypes.NameIdentifier).Value);

            return usuarioId;
        }
        catch
        {
            // Si el token es inválido o expiró, devolvemos null
            return null;
        }
    }
}
