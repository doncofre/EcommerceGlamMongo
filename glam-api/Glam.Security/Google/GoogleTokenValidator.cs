using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;

namespace Glam.Security.Google;

/// <summary>Datos de la cuenta de Google ya verificados.</summary>
public record GoogleUsuario(string GoogleId, string Email, bool EmailVerificado, string? Nombre, string? Apellido);

public interface IGoogleTokenValidator
{
    /// <summary>Client ID de Google configurado (vacío = login con Google deshabilitado).</summary>
    string ClientId { get; }

    /// <summary>
    /// Valida el ID token que devuelve "Sign in with Google" (firma, emisor, audiencia y vencimiento).
    /// Devuelve null si el token no es válido.
    /// </summary>
    Task<GoogleUsuario?> ValidarAsync(string idToken);
}

/// <summary>
/// Valida ID tokens de Google con las claves públicas de Google (JWKS),
/// sin paquetes extra: usa Microsoft.IdentityModel, que ya viene con JwtBearer.
/// Las claves se cachean y se renuevan solas.
/// </summary>
public class GoogleTokenValidator : IGoogleTokenValidator
{
    private static readonly string[] EmisoresValidos = ["https://accounts.google.com", "accounts.google.com"];

    private readonly Microsoft.IdentityModel.Protocols.ConfigurationManager<OpenIdConnectConfiguration> _configGoogle = new(
        "https://accounts.google.com/.well-known/openid-configuration",
        new OpenIdConnectConfigurationRetriever(),
        new HttpDocumentRetriever { RequireHttps = true });

    private readonly JsonWebTokenHandler _handler = new();

    public string ClientId { get; }

    public GoogleTokenValidator(IConfiguration configuration)
    {
        ClientId = configuration["Google:ClientId"]?.Trim() ?? string.Empty;
    }

    public async Task<GoogleUsuario?> ValidarAsync(string idToken)
    {
        if (string.IsNullOrEmpty(ClientId) || string.IsNullOrWhiteSpace(idToken))
            return null;

        var config = await _configGoogle.GetConfigurationAsync(CancellationToken.None);

        var resultado = await _handler.ValidateTokenAsync(idToken, new TokenValidationParameters
        {
            ValidIssuers = EmisoresValidos,
            ValidAudience = ClientId,
            IssuerSigningKeys = config.SigningKeys,
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ClockSkew = TimeSpan.FromMinutes(2)
        });

        if (!resultado.IsValid)
        {
            // Si Google rotó las claves, refrescar y reintentar una vez
            if (resultado.Exception is SecurityTokenSignatureKeyNotFoundException)
            {
                _configGoogle.RequestRefresh();
                return await ReintentarAsync(idToken);
            }
            return null;
        }

        return Extraer(resultado.Claims);
    }

    private async Task<GoogleUsuario?> ReintentarAsync(string idToken)
    {
        var config = await _configGoogle.GetConfigurationAsync(CancellationToken.None);
        var resultado = await _handler.ValidateTokenAsync(idToken, new TokenValidationParameters
        {
            ValidIssuers = EmisoresValidos,
            ValidAudience = ClientId,
            IssuerSigningKeys = config.SigningKeys,
            ClockSkew = TimeSpan.FromMinutes(2)
        });
        return resultado.IsValid ? Extraer(resultado.Claims) : null;
    }

    private static GoogleUsuario? Extraer(IDictionary<string, object> claims)
    {
        string? Leer(string clave) => claims.TryGetValue(clave, out var v) ? v?.ToString() : null;

        var sub = Leer("sub");
        var email = Leer("email");
        if (string.IsNullOrEmpty(sub) || string.IsNullOrEmpty(email)) return null;

        var verificado = claims.TryGetValue("email_verified", out var ev)
            && (ev is bool b ? b : string.Equals(ev?.ToString(), "true", StringComparison.OrdinalIgnoreCase));

        return new GoogleUsuario(sub, email, verificado, Leer("given_name") ?? Leer("name"), Leer("family_name"));
    }
}
