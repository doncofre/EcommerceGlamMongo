using Glam.Services.DTOs.Cursos;
using Glam.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Glam.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CursosController : ControllerBase
{
    private readonly ICursoService _cursoService;

    public CursosController(ICursoService cursoService)
    {
        _cursoService = cursoService;
    }

    /// <summary>Lista cursos activos (público, sin videos).</summary>
    [HttpGet]
    public async Task<IActionResult> GetTodos()
    {
        var cursos = await _cursoService.GetTodosPublicoAsync();
        return Ok(cursos);
    }

    /// <summary>Lista TODOS los cursos incluyendo inactivos (solo admin/empleado).</summary>
    [HttpGet("admin")]
    [Authorize(Policy = "SoloAdmin")]
    public async Task<IActionResult> GetTodosAdmin()
    {
        var cursos = await _cursoService.GetTodosAdminAsync();
        return Ok(cursos);
    }

    /// <summary>
    /// Obtiene el detalle de un curso.
    /// Si el usuario tiene acceso, incluye las URLs de los videos.
    /// </summary>
    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(int id)
    {
        int? usuarioId = null;
        var claim = User.FindFirst(ClaimTypes.NameIdentifier);
        if (claim != null)
            usuarioId = int.Parse(claim.Value);

        var curso = await _cursoService.GetByIdAsync(id, usuarioId);
        if (curso == null) return NotFound(new { exito = false, mensaje = "No se encontró el recurso solicitado." });
        return Ok(curso);
    }

    /// <summary>Obtiene los cursos comprados por el usuario logueado.</summary>
    [HttpGet("mis-cursos")]
    [Authorize]
    public async Task<IActionResult> GetMisCursos()
    {
        var usuarioId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        var cursos = await _cursoService.GetCursosDeUsuarioAsync(usuarioId);
        return Ok(cursos);
    }

    /// <summary>Crea un nuevo curso (solo admin/empleado).</summary>
    [HttpPost]
    [Authorize(Policy = "SoloAdmin")]
    public async Task<IActionResult> Crear([FromBody] CrearCursoDto dto)
    {
        var curso = await _cursoService.CrearAsync(dto);
        return CreatedAtAction(nameof(GetById), new { id = curso.Id }, curso);
    }

    /// <summary>Actualiza un curso (solo admin/empleado).</summary>
    [HttpPut("{id}")]
    [Authorize(Policy = "SoloAdmin")]
    public async Task<IActionResult> Actualizar(int id, [FromBody] CrearCursoDto dto)
    {
        var curso = await _cursoService.ActualizarAsync(id, dto);
        return Ok(curso);
    }

    /// <summary>Desactiva un curso (solo admin/empleado).</summary>
    [HttpDelete("{id}")]
    [Authorize(Policy = "SoloAdmin")]
    public async Task<IActionResult> Eliminar(int id)
    {
        await _cursoService.EliminarAsync(id);
        return NoContent();
    }
}
