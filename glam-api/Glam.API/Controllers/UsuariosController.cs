using Glam.Services.DTOs.Usuarios;
using Glam.Services.DTOs.Auth;
using Glam.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Glam.API.Swagger;

namespace Glam.API.Controllers;

/// <summary>
/// Usuarios: gestión (solo admin), perfil propio y direcciones de envío.
/// Todos los endpoints requieren sesión.
/// </summary>
[ApiController]
[Produces("application/json")]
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

    /// <summary>Lista todos los usuarios (solo admin).</summary>
    /// <response code="200">Usuarios.</response>
    [HttpGet]
    [Authorize(Policy = "SoloAdmin")]
    [ProducesResponseType(typeof(IEnumerable<UsuarioListadoDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetTodos()
    {
        var usuarios = await _usuarioService.GetTodosAsync();
        return Ok(usuarios);
    }

    /// <summary>Obtiene un usuario por Id (solo admin).</summary>
    /// <param name="id">Id del usuario.</param>
    /// <response code="200">Usuario encontrado.</response>
    /// <response code="404">No existe el usuario.</response>
    [HttpGet("{id:int}")]
    [Authorize(Policy = "SoloAdmin")]
    [ProducesResponseType(typeof(UsuarioResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(int id)
    {
        var usuario = await _usuarioService.GetByIdAsync(id);
        if (usuario == null) return NotFound(new { exito = false, mensaje = "No se encontró el recurso solicitado." });
        return Ok(usuario);
    }

    /// <summary>Actualiza los datos de un usuario (solo admin).</summary>
    /// <param name="id">Id del usuario.</param>
    /// <response code="200">Usuario actualizado.</response>
    /// <response code="400">Datos inválidos.</response>
    /// <response code="404">No existe el usuario.</response>
    [HttpPut("{id:int}")]
    [Authorize(Policy = "SoloAdmin")]
    [ProducesResponseType(typeof(UsuarioResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Actualizar(int id, [FromBody] ActualizarUsuarioDto dto)
    {
        var solicitanteId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        var usuario = await _usuarioService.ActualizarAsync(id, dto, solicitanteId);
        return Ok(usuario);
    }

    /// <summary>Cambia el tipo de cliente / rol de un usuario (solo admin).</summary>
    /// <remarks>
    /// Tipos: 1 Administrador y 2 Empleado (rol `admin`); 3 Mayorista, 4 Minorista y 5 Cliente Habitual (rol `user`).
    /// </remarks>
    /// <param name="id">Id del usuario.</param>
    /// <response code="200">Rol actualizado.</response>
    /// <response code="400">Tipo inválido o el admin intenta quitarse su propio rol.</response>
    /// <response code="404">No existe el usuario.</response>
    [HttpPatch("{id:int}/rol")]
    [Authorize(Policy = "SoloAdmin")]
    [ProducesResponseType(typeof(UsuarioListadoDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CambiarRol(int id, [FromBody] CambiarRolDto dto)
    {
        var solicitanteId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        var usuario = await _usuarioService.CambiarRolAsync(id, dto.TipoUsuarioId, solicitanteId);
        return Ok(usuario);
    }

    /// <summary>Da de baja un usuario (baja lógica, solo admin).</summary>
    /// <param name="id">Id del usuario.</param>
    /// <response code="204">Usuario dado de baja.</response>
    /// <response code="404">No existe el usuario.</response>
    [HttpDelete("{id:int}")]
    [Authorize(Policy = "SoloAdmin")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Desactivar(int id)
    {
        var solicitanteId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        await _usuarioService.DesactivarAsync(id, solicitanteId);
        return NoContent();
    }

    // =============================================
    // PERFIL: el usuario autenticado gestiona sus propios datos
    // =============================================

    /// <summary>Devuelve el perfil del usuario autenticado.</summary>
    /// <response code="200">Perfil.</response>
    [HttpGet("perfil")]
    [ProducesResponseType(typeof(UsuarioResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetPerfil()
    {
        var usuarioId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        var usuario = await _usuarioService.GetByIdAsync(usuarioId);
        if (usuario == null) return NotFound(new { exito = false, mensaje = "No se encontró el recurso solicitado." });
        return Ok(usuario);
    }

    /// <summary>Actualiza el perfil del usuario autenticado.</summary>
    /// <response code="200">Perfil actualizado.</response>
    /// <response code="400">Datos inválidos.</response>
    [HttpPut("perfil")]
    [ProducesResponseType(typeof(UsuarioResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ActualizarPerfil([FromBody] ActualizarPerfilDto dto)
    {
        var usuarioId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        var usuario = await _usuarioService.ActualizarPerfilAsync(usuarioId, dto);
        return Ok(usuario);
    }

    /// <summary>Cambia la contraseña del usuario autenticado.</summary>
    /// <response code="200">Contraseña actualizada.</response>
    /// <response code="400">Contraseña actual incorrecta o nueva contraseña inválida.</response>
    [HttpPost("cambiar-password")]
    [ProducesResponseType(typeof(MensajeResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CambiarPassword([FromBody] CambiarPasswordDto dto)
    {
        var usuarioId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        await _usuarioService.CambiarPasswordAsync(usuarioId, dto);
        return Ok(new { mensaje = "Contraseña actualizada correctamente." });
    }

    // =============================================
    // DIRECCIONES DE ENVÍO
    // =============================================

    /// <summary>Lista las direcciones de envío del usuario autenticado.</summary>
    /// <response code="200">Direcciones.</response>
    [HttpGet("direcciones")]
    [ProducesResponseType(typeof(IEnumerable<DireccionEnvioDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetDirecciones()
    {
        var usuarioId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        var direcciones = await _usuarioService.GetDireccionesAsync(usuarioId);
        return Ok(direcciones);
    }

    /// <summary>Agrega una dirección de envío al usuario autenticado.</summary>
    /// <response code="200">Dirección creada.</response>
    /// <response code="400">Datos inválidos.</response>
    [HttpPost("direcciones")]
    [ProducesResponseType(typeof(DireccionEnvioDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> AgregarDireccion([FromBody] CrearDireccionDto dto)
    {
        var usuarioId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        var direccion = await _usuarioService.AgregarDireccionAsync(usuarioId, dto);
        return Ok(direccion);
    }

    /// <summary>Elimina una dirección de envío propia.</summary>
    /// <param name="direccionId">Id de la dirección.</param>
    /// <response code="204">Dirección eliminada.</response>
    /// <response code="404">No existe la dirección o no es del usuario.</response>
    [HttpDelete("direcciones/{direccionId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> EliminarDireccion(int direccionId)
    {
        var usuarioId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        await _usuarioService.EliminarDireccionAsync(direccionId, usuarioId);
        return NoContent();
    }

    /// <summary>Actualiza una dirección de envío.</summary>
    /// <param name="direccionId">Id de la dirección.</param>
    /// <response code="200">Dirección actualizada.</response>
    /// <response code="400">Datos inválidos.</response>
    /// <response code="404">No existe la dirección.</response>
    [HttpPut("direcciones/{direccionId:int}")]
    [ProducesResponseType(typeof(DireccionEnvioDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ActualizarDireccion(int direccionId, [FromBody] CrearDireccionDto dto)
    {
        var direccion = await _usuarioService.ActualizarDireccionAsync(direccionId, dto);
        return Ok(direccion);
    }

    /// <summary>Marca una dirección como principal.</summary>
    /// <param name="direccionId">Id de la dirección.</param>
    /// <response code="204">Dirección marcada como principal.</response>
    /// <response code="404">No existe la dirección o no es del usuario.</response>
    [HttpPut("direcciones/{direccionId:int}/principal")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SetDireccionPrincipal(int direccionId)
    {
        var usuarioId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        await _usuarioService.SetDireccionPrincipalAsync(direccionId, usuarioId);
        return NoContent();
    }
}
