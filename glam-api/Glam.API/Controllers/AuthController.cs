using Glam.Services.DTOs.Auth;
using Glam.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using System.Security.Claims;

namespace Glam.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    /// <summary>Inicia sesión y devuelve un JWT + refresh token.</summary>
    [HttpPost("login")]
    [EnableRateLimiting("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequestDto request)
    {
        var resultado = await _authService.LoginAsync(request);
        return Ok(resultado);
    }

    /// <summary>
    /// Inicia sesión con Google. Si es la primera vez, crea la cuenta automáticamente.
    /// Recibe el ID token ("credential") del botón de Google.
    /// </summary>
    [HttpPost("google")]
    [EnableRateLimiting("login")]
    public async Task<IActionResult> LoginGoogle([FromBody] GoogleLoginDto request)
    {
        var resultado = await _authService.LoginConGoogleAsync(request.Credential);
        return Ok(resultado);
    }

    /// <summary>Client ID público de Google para el botón del front (vacío = deshabilitado).</summary>
    [HttpGet("google/config")]
    public IActionResult GoogleConfig([FromServices] Glam.Security.Google.IGoogleTokenValidator google)
        => Ok(new { clientId = google.ClientId });

    /// <summary>
    /// Registra un nuevo usuario y envía un email de confirmación.
    /// El usuario NO puede loguearse hasta confirmar su email.
    /// </summary>
    [HttpPost("registro")]
    public async Task<IActionResult> Registro([FromBody] RegistrarUsuarioDto request)
    {
        var usuario = await _authService.RegistrarAsync(request);
        return CreatedAtAction(nameof(Login), new
        {
            mensaje = "Cuenta creada. Revisá tu email para confirmarla antes de iniciar sesión.",
            usuario
        });
    }

    /// <summary>
    /// Confirma el email del usuario usando el token recibido por email.
    /// El frontend redirige a esta URL cuando el usuario hace click en el link.
    /// </summary>
    [HttpGet("confirmar-email")]
    public async Task<IActionResult> ConfirmarEmail([FromQuery] string token)
    {
        if (string.IsNullOrWhiteSpace(token))
            return BadRequest(new { mensaje = "Token inválido." });

        await _authService.ConfirmarEmailAsync(token);
        return Ok(new { mensaje = "Email confirmado correctamente. Ya podés iniciar sesión." });
    }

    /// <summary>
    /// Reenvía el email de confirmación.
    /// Siempre responde OK para no filtrar si el email existe.
    /// </summary>
    [HttpPost("reenviar-confirmacion")]
    public async Task<IActionResult> ReenviarConfirmacion([FromBody] EmailDto request)
    {
        await _authService.ReenviarConfirmacionAsync(request.Email);
        return Ok(new { mensaje = "Si el email existe y no está confirmado, recibirás un nuevo link." });
    }

    /// <summary>
    /// Inicia el flujo de reset de contraseña: genera un token y envía el email.
    /// Siempre responde OK para no filtrar si el email existe.
    /// </summary>
    [HttpPost("olvide-password")]
    [EnableRateLimiting("login")] // Mismo rate limit que el login para evitar spam
    public async Task<IActionResult> OlvidePassword([FromBody] EmailDto request)
    {
        await _authService.OlvidePasswordAsync(request.Email);
        return Ok(new { mensaje = "Si el email está registrado, recibirás un link para restablecer tu contraseña." });
    }

    /// <summary>Valida el token de reset y actualiza la contraseña.</summary>
    [HttpPost("reset-password")]
    public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordDto request)
    {
        await _authService.ResetPasswordAsync(request.Token, request.NuevaPassword);
        return Ok(new { mensaje = "Contraseña actualizada correctamente. Ya podés iniciar sesión." });
    }

    /// <summary>Renueva el JWT usando el refresh token.</summary>
    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh([FromBody] string refreshToken)
    {
        var resultado = await _authService.RefreshTokenAsync(refreshToken);
        return Ok(resultado);
    }

    /// <summary>Cierra sesión y revoca todos los refresh tokens del usuario.</summary>
    [HttpPost("logout")]
    [Authorize]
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
