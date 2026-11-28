using Glam.Services.DTOs.Productos;
using Glam.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Glam.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CategoriasController : ControllerBase
{
    private readonly ICategoriaService _categoriaService;

    public CategoriasController(ICategoriaService categoriaService)
    {
        _categoriaService = categoriaService;
    }

    /// <summary>Lista todas las categorías activas con sus subcategorías (público).</summary>
    [HttpGet]
    public async Task<IActionResult> GetTodas()
    {
        var categorias = await _categoriaService.GetTodasAsync();
        return Ok(categorias);
    }

    /// <summary>Obtiene una categoría por Id (público).</summary>
    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(int id)
    {
        var categoria = await _categoriaService.GetByIdAsync(id);
        if (categoria == null) return NotFound(new { exito = false, mensaje = "No se encontró el recurso solicitado." });
        return Ok(categoria);
    }

    /// <summary>Crea una nueva categoría (solo admin).</summary>
    [HttpPost]
    [Authorize(Policy = "SoloAdmin")]
    public async Task<IActionResult> Crear([FromBody] CrearCategoriaDto dto)
    {
        var categoria = await _categoriaService.CrearAsync(dto);
        return CreatedAtAction(nameof(GetById), new { id = categoria.Id }, categoria);
    }

    /// <summary>Actualiza el nombre de una categoría (solo admin).</summary>
    [HttpPut("{id}")]
    [Authorize(Policy = "SoloAdmin")]
    public async Task<IActionResult> Actualizar(int id, [FromBody] ActualizarCategoriaDto dto)
    {
        var categoria = await _categoriaService.ActualizarAsync(id, dto.Nombre);
        return Ok(categoria);
    }

    /// <summary>Elimina (soft delete) una categoría (solo admin).</summary>
    [HttpDelete("{id}")]
    [Authorize(Policy = "SoloAdmin")]
    public async Task<IActionResult> Eliminar(int id)
    {
        await _categoriaService.EliminarAsync(id);
        return NoContent();
    }
}
