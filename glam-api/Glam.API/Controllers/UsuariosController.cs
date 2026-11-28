using Glam.Services.DTOs.Usuarios;
using Glam.Services.DTOs.Auth;
using Glam.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Glam.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class UsuariosController : ControllerBase
{
    private readonly IUsuarioService _usuarioService;

    public UsuariosController(IUsuarioService usuarioService)
    {
        _usuarioService = usuarioService;
    }

    // =============================================
    // ADMIN: gestión de todos los usuarios
    // =============================================

    /// <summary>Lista todos los usuarios (solo admin/empleado).</summary>
    [HttpGet]
    [Authorize(Policy = "SoloAdmin")]
    public async Task<IActionResult> GetTodos()
    {
        var usuarios = await _usuarioService.GetTodosAsync();
        return Ok(usuarios);
    }

    /// <summary>Obtiene el detalle de un usuario por ID (solo admin/empleado).</summary>
    [HttpGet("{id:int}")]
    [Authorize(Policy = "SoloAdmin")]
    public async Task<IActionResult> GetById(int id)
    {
        var usuario = await _usuarioService.GetByIdAsync(id);
        if (usuario == null) return NotFound(new { exito = false, mensaje = "No se encontró el recurso solicitado." });
        return Ok(usuario);
    }

    /// <summary>Actualiza datos de un usuario (solo admin/empleado).</summary>
    [HttpPut("{id:int}")]
    [Authorize(Policy = "SoloAdmin")]
    public async Task<IActionResult> Actualizar(int id, [FromBody] ActualizarUsuarioDto dto)
    {
        var solicitanteId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        var usuario = await _usuarioService.ActualizarAsync(id, dto, solicitanteId);
        return Ok(usuario);
    }

    /// <summary>Cambia el rol de un usuario (solo admin).</summary>
    [HttpPatch("{id:int}/rol")]
    [Authorize(Policy = "SoloAdmin")]
    public async Task<IActionResult> CambiarRol(int id, [FromBody] CambiarRolDto dto)
    {
        var solicitanteId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        var usuario = await _usuarioService.CambiarRolAsync(id, dto.TipoUsuarioId, solicitanteId);
        return Ok(usuario);
    }

    /// <summary>Desactiva un usuario (soft delete, solo admin).</summary>
    [HttpDelete("{id:int}")]
    [Authorize(Policy = "SoloAdmin")]
    public async Task<IActionResult> Desactivar(int id)
    {
        var solicitanteId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        await _usuarioService.DesactivarAsync(id, solicitanteId);
        return NoContent();
    }

    // =============================================
    // PERFIL: el usuario autenticado gestiona sus propios datos
    // =============================================

    /// <summary>Obtiene el perfil del usuario autenticado.</summary>
    [HttpGet("perfil")]
    public async Task<IActionResult> GetPerfil()
    {
        var usuarioId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        var usuario = await _usuarioService.GetByIdAsync(usuarioId);
        if (usuario == null) return NotFound(new { exito = false, mensaje = "No se encontró el recurso solicitado." });
        return Ok(usuario);
    }

    /// <summary>Actualiza datos básicos del perfil del usuario autenticado.</summary>
    [HttpPut("perfil")]
    public async Task<IActionResult> ActualizarPerfil([FromBody] ActualizarPerfilDto dto)
    {
        var usuarioId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        var usuario = await _usuarioService.ActualizarPerfilAsync(usuarioId, dto);
        return Ok(usuario);
    }

    /// <summary>Cambia la contraseña del usuario autenticado.</summary>
    [HttpPost("cambiar-password")]
    public async Task<IActionResult> CambiarPassword([FromBody] CambiarPasswordDto dto)
    {
        var usuarioId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        await _usuarioService.CambiarPasswordAsync(usuarioId, dto);
        return Ok(new { mensaje = "Contraseña actualizada correctamente." });
    }

    // =============================================
    // DIRECCIONES DE ENVÍO
    // =============================================

    /// <summary>Obtiene las direcciones de envío del usuario autenticado.</summary>
    [HttpGet("direcciones")]
    public async Task<IActionResult> GetDirecciones()
    {
        var usuarioId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        var direcciones = await _usuarioService.GetDireccionesAsync(usuarioId);
        return Ok(direcciones);
    }

    /// <summary>Agrega una dirección de envío al usuario autenticado.</summary>
    [HttpPost("direcciones")]
    public async Task<IActionResult> AgregarDireccion([FromBody] CrearDireccionDto dto)
    {
        var usuarioId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        var direccion = await _usuarioService.AgregarDireccionAsync(usuarioId, dto);
        return Ok(direccion);
    }

    /// <summary>Elimina una dirección de envío.</summary>
    [HttpDelete("direcciones/{direccionId:int}")]
    public async Task<IActionResult> EliminarDireccion(int direccionId)
    {
        var usuarioId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        await _usuarioService.EliminarDireccionAsync(direccionId, usuarioId);
        return NoContent();
    }

    /// <summary>Actualiza los datos de una dirección de envío.</summary>
    [HttpPut("direcciones/{direccionId:int}")]
    public async Task<IActionResult> ActualizarDireccion(int direccionId, [FromBody] CrearDireccionDto dto)
    {
        var direccion = await _usuarioService.ActualizarDireccionAsync(direccionId, dto);
        return Ok(direccion);
    }

    /// <summary>Marca una dirección como principal del usuario autenticado.</summary>
    [HttpPut("direcciones/{direccionId:int}/principal")]
    public async Task<IActionResult> SetDireccionPrincipal(int direccionId)
    {
        var usuarioId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        await _usuarioService.SetDireccionPrincipalAsync(direccionId, usuarioId);
        return NoContent();
    }
}
