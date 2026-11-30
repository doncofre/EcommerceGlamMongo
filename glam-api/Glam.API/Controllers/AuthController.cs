using Glam.Services.DTOs.Auth;
using Glam.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using System.Security.Claims;
using Glam.API.Swagger;

namespace Glam.API.Controllers;

/// <summary>
/// Autenticación: login (email o Google), registro, confirmación de email,
/// recuperación de contraseña, renovación del token y logout.
/// </summary>
[ApiController]
[Produces("application/json")]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    /// <summary>Inicia sesión con email y contraseña.</summary>
    /// <remarks>
    /// Devuelve el JWT (`token`), su vencimiento y un `refreshToken`. Usalo en el botón **Authorize** como `Bearer {token}`.
    /// Límite: 10 intentos por minuto por IP (429 si se supera).
    ///
    /// Ejemplo:
    ///
    ///     POST /api/auth/login
    ///     { "email": "admin@glam.com", "password": "Admin123!" }
    /// </remarks>
    /// <response code="200">Login correcto: token y datos del usuario.</response>
    /// <response code="400">Datos inválidos.</response>
    /// <response code="401">Email o contraseña incorrectos, o email sin confirmar.</response>
    [HttpPost("login")]
    [EnableRateLimiting("login")]
    [ProducesResponseType(typeof(LoginResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> Login([FromBody] LoginRequestDto request)
    {
        var resultado = await _authService.LoginAsync(request);
        return Ok(resultado);
    }

    /// <summary>Inicia sesión con Google.</summary>
    /// <remarks>
    /// Recibe el ID token ("credential") que devuelve el botón de Google. Si es la primera vez,
    /// crea la cuenta automáticamente con rol `user`.
    /// </remarks>
    /// <response code="200">Login correcto.</response>
    /// <response code="401">Token de Google inválido o login con Google deshabilitado.</response>
    [HttpPost("google")]
    [EnableRateLimiting("login")]
    [ProducesResponseType(typeof(LoginResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> LoginGoogle([FromBody] GoogleLoginDto request)
    {
        var resultado = await _authService.LoginConGoogleAsync(request.Credential);
        return Ok(resultado);
    }

    /// <summary>Devuelve el Client ID público de Google para el botón del front.</summary>
    /// <remarks>
    /// Si viene vacío, el login con Google está deshabilitado.
    /// </remarks>
    /// <param name="google">Servicio interno (no es un parámetro de la request).</param>
    /// <response code="200">Client ID (puede ser vacío).</response>
    [HttpGet("google/config")]
    [ProducesResponseType(typeof(GoogleConfigResponse), StatusCodes.Status200OK)]
    public IActionResult GoogleConfig([FromServices] Glam.Security.Google.IGoogleTokenValidator google)
        => Ok(new { clientId = google.ClientId });

    /// <summary>Registra un nuevo usuario.</summary>
    /// <remarks>
    /// Todo registro recibe rol `user` (tipo Minorista). Si la confirmación de email está activa,
    /// no puede iniciar sesión hasta confirmar el email.
    ///
    /// Ejemplo:
    ///
    ///     POST /api/auth/registro
    ///     { "nombre": "Ana", "apellido": "Pérez", "email": "ana@mail.com", "password": "Clave123!" }
    /// </remarks>
    /// <response code="201">Usuario creado.</response>
    /// <response code="400">Datos inválidos o email ya registrado.</response>
    [HttpPost("registro")]
    [ProducesResponseType(typeof(RegistroResponse<UsuarioResponseDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Registro([FromBody] RegistrarUsuarioDto request)
    {
        var usuario = await _authService.RegistrarAsync(request);
        return CreatedAtAction(nameof(Login), new
        {
            mensaje = "Cuenta creada. Revisá tu email para confirmarla antes de iniciar sesión.",
            usuario
        });
    }

    /// <summary>Confirma el email con el token recibido por correo.</summary>
    /// <param name="token">Token del link de confirmación.</param>
    /// <response code="200">Email confirmado.</response>
    /// <response code="400">Token inválido o vencido.</response>
    [HttpGet("confirmar-email")]
    [ProducesResponseType(typeof(MensajeResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ConfirmarEmail([FromQuery] string token)
    {
        if (string.IsNullOrWhiteSpace(token))
            return BadRequest(new { mensaje = "Token inválido." });

        await _authService.ConfirmarEmailAsync(token);
        return Ok(new { mensaje = "Email confirmado correctamente. Ya podés iniciar sesión." });
    }

    /// <summary>Reenvía el email de confirmación.</summary>
    /// <remarks>
    /// Siempre responde 200 para no revelar si el email existe.
    /// </remarks>
    /// <response code="200">Solicitud recibida.</response>
    [HttpPost("reenviar-confirmacion")]
    [ProducesResponseType(typeof(MensajeResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ReenviarConfirmacion([FromBody] EmailDto request)
    {
        await _authService.ReenviarConfirmacionAsync(request.Email);
        return Ok(new { mensaje = "Si el email existe y no está confirmado, recibirás un nuevo link." });
    }

    /// <summary>Inicia la recuperación de contraseña.</summary>
    /// <remarks>
    /// Envía un email con un link para restablecerla. Siempre responde 200 para no revelar si el email existe.
    /// </remarks>
    /// <response code="200">Solicitud recibida.</response>
    [HttpPost("olvide-password")]
    [EnableRateLimiting("login")] // Mismo rate limit que el login para evitar spam
    [ProducesResponseType(typeof(MensajeResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> OlvidePassword([FromBody] EmailDto request)
    {
        await _authService.OlvidePasswordAsync(request.Email);
        return Ok(new { mensaje = "Si el email está registrado, recibirás un link para restablecer tu contraseña." });
    }

    /// <summary>Restablece la contraseña con el token recibido por email.</summary>
    /// <response code="200">Contraseña actualizada.</response>
    /// <response code="400">Token inválido o vencido, o contraseña que no cumple los requisitos.</response>
    [HttpPost("reset-password")]
    [ProducesResponseType(typeof(MensajeResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordDto request)
    {
        await _authService.ResetPasswordAsync(request.Token, request.NuevaPassword);
        return Ok(new { mensaje = "Contraseña actualizada correctamente. Ya podés iniciar sesión." });
    }

    /// <summary>Renueva el JWT usando el refresh token.</summary>
    /// <remarks>
    /// El body es el refresh token como string JSON:
    ///
    ///     "b1f0c2...e9"
    ///
    /// Cada refresh token se usa una sola vez: la respuesta trae uno nuevo.
    /// </remarks>
    /// <param name="refreshToken">Refresh token recibido en el login.</param>
    /// <response code="200">Tokens nuevos.</response>
    /// <response code="401">Refresh token inválido, usado, revocado o vencido.</response>
    [HttpPost("refresh")]
    [ProducesResponseType(typeof(LoginResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Refresh([FromBody] string refreshToken)
    {
        var resultado = await _authService.RefreshTokenAsync(refreshToken);
        return Ok(resultado);
    }

    /// <summary>Cierra la sesión del usuario autenticado.</summary>
    /// <remarks>
    /// Revoca todos sus refresh tokens (sesiones guardadas en la colección `refreshTokens`).
    /// </remarks>
    /// <response code="200">Sesión cerrada.</response>
    [HttpPost("logout")]
    [Authorize]
    [ProducesResponseType(typeof(MensajeResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> Logout()
    {
        var usuarioId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        await _authService.CerrarSesionAsync(usuarioId);
        return Ok(new { mensaje = "Sesión cerrada correctamente." });
    }
}

// --- DTOs simples para los nuevos endpoints ---

public record EmailDto(string Email);

public record ResetPasswordDto(string Token, string NuevaPassword);
