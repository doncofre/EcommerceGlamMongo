using Glam.Data.Context;
using Glam.Data.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Driver;
using System.Security.Claims;

namespace Glam.API.Controllers;

/// <summary>
/// Panel de sesiones (solo admin).
/// Cada sesión es un refresh token persistido en la colección "refreshTokens".
/// Una sesión está activa si no fue usada (rotada), ni revocada, ni expiró.
/// Al revocarla, el usuario no puede renovar su JWT y debe volver a iniciar sesión.
/// </summary>
[ApiController]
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
    [HttpGet]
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

    /// <summary>Revoca (cierra) una sesión puntual.</summary>
    [HttpDelete("{id:int}")]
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

    /// <summary>Revoca todas las sesiones activas de un usuario.</summary>
    [HttpDelete("usuario/{usuarioId:int}")]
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
