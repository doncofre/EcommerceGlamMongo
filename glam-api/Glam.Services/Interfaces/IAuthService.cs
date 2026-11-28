using Glam.Services.DTOs.Auth;

namespace Glam.Services.Interfaces;

/// <summary>
/// Servicio de autenticación: login, registro, tokens y flujos de email.
/// </summary>
public interface IAuthService
{
    Task<LoginResponseDto> LoginAsync(LoginRequestDto request);

    /// <summary>Inicia sesión con Google; si el email no existe, crea la cuenta (ya confirmada).</summary>
    Task<LoginResponseDto> LoginConGoogleAsync(string credential);
    Task<LoginResponseDto> RefreshTokenAsync(string refreshToken);
    Task<UsuarioResponseDto> RegistrarAsync(RegistrarUsuarioDto request);
    Task CerrarSesionAsync(int usuarioId);

    /// <summary>Confirma el email del usuario usando el token recibido por email.</summary>
    Task ConfirmarEmailAsync(string token);

    /// <summary>Reenvía el email de confirmación si el usuario no lo recibió.</summary>
    Task ReenviarConfirmacionAsync(string email);

    /// <summary>Genera un token de reset y envía el email con el link.</summary>
    Task OlvidePasswordAsync(string email);

    /// <summary>Valida el token de reset y actualiza la contraseña.</summary>
    Task ResetPasswordAsync(string token, string nuevaPassword);
}
