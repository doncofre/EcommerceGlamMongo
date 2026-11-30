using Glam.Data.Context;
using Glam.Data.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Driver;
using System.Security.Claims;
using Glam.API.Swagger;

namespace Glam.API.Controllers;

/// <summary>
/// Panel de sesiones (solo admin).
/// Cada sesión es un refresh token guardado en la colección refreshTokens.
/// Al revocarla, el usuario no puede renovar su JWT y tiene que volver a iniciar sesión.
/// </summary>
[ApiController]
[Produces("application/json")]
[Route("api/[controller]")]
[Authorize(Policy = "SoloAdmin")]
public class SesionesController : ControllerBase
{
    private readonly GlamDbContext _context;

    public SesionesController(GlamDbContext context)
    {
        _context = context;
    }

    public record SesionDto(
        int Id,
        int UsuarioId,
        string Usuario,
        string Email,
        string Rol,
        DateTime FechaCreacion,
        DateTime FechaExpiracion,
        bool EsSesionActual);

    /// <summary>Lista las sesiones activas de todos los usuarios, las más recientes primero.</summary>
    /// <remarks>
    /// Una sesión está activa si no fue usada, ni revocada, ni venció.
    /// </remarks>
    /// <response code="200">Sesiones activas.</response>
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<SesionDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetActivas()
    {
        var ahora = DateTime.UtcNow;
        var tokens = await _context.RefreshTokens.ToListAsync(
            t => !t.Usado && !t.Revocado && t.FechaExpiracion > ahora,
            q => q.SortByDescending(t => t.FechaCreacion));

        var ids = tokens.Select(t => t.UsuarioId).Distinct().ToList();
        var usuarios = (await _context.Usuarios.ToListAsync(
                Builders<Usuario>.Filter.In(u => u.Id, ids)))
            .ToDictionary(u => u.Id);

        // La sesión actual no se puede identificar por el JWT; se marca la más reciente del admin.
        var miId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        var miUltima = tokens.FirstOrDefault(t => t.UsuarioId == miId)?.Id;

        return Ok(tokens.Select(t =>
        {
            usuarios.TryGetValue(t.UsuarioId, out var u);
            return new SesionDto(
                t.Id,
                t.UsuarioId,
                u == null ? "(usuario eliminado)" : $"{u.Nombre} {u.Apellido}",
                u?.Email ?? string.Empty,
                u == null ? Roles.User : Roles.DeTipoUsuario(u.TipoUsuarioId),
                t.FechaCreacion,
                t.FechaExpiracion,
                t.Id == miUltima);
        }));
    }

    /// <summary>Cierra (revoca) una sesión.</summary>
    /// <param name="id">Id de la sesión.</param>
    /// <response code="204">Sesión revocada.</response>
    /// <response code="404">No existe la sesión.</response>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Revocar(int id)
    {
        var token = await _context.RefreshTokens.FindAsync(id);
        if (token == null)
            return NotFound(new { exito = false, mensaje = $"No existe la sesión {id}." });

        token.Revocado = true;
        _context.RefreshTokens.Update(token);
        await _context.SaveChangesAsync();
        return NoContent();
    }

    /// <summary>Cierra todas las sesiones activas de un usuario.</summary>
    /// <param name="usuarioId">Id del usuario.</param>
    /// <response code="204">Sesiones revocadas.</response>
    /// <response code="404">No existe el usuario.</response>
    [HttpDelete("usuario/{usuarioId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RevocarDeUsuario(int usuarioId)
    {
        if (await _context.Usuarios.FindAsync(usuarioId) == null)
            return NotFound(new { exito = false, mensaje = $"No existe el usuario {usuarioId}." });

        var tokens = await _context.RefreshTokens.ToListAsync(
            t => t.UsuarioId == usuarioId && !t.Revocado && !t.Usado);
        foreach (var t in tokens)
        {
            t.Revocado = true;
            _context.RefreshTokens.Update(t);
        }
        await _context.SaveChangesAsync();
        return NoContent();
    }
}
