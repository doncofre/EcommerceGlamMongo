using Glam.Services.DTOs.Productos;
using Glam.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Glam.API.Swagger;

namespace Glam.API.Controllers;

/// <summary>
/// Categorías de productos (árbol con subcategorías).
/// CRUD completo: lectura pública; alta, modificación y baja lógica solo admin.
/// </summary>
[ApiController]
[Produces("application/json")]
[Route("api/[controller]")]
public class CategoriasController : ControllerBase
{
    private readonly ICategoriaService _categoriaService;

    public CategoriasController(ICategoriaService categoriaService)
    {
        _categoriaService = categoriaService;
    }

    /// <summary>Lista las categorías activas en forma de árbol.</summary>
    /// <remarks>
    /// Cada categoría trae sus `subcategorias` (anidadas a cualquier profundidad).
    /// </remarks>
    /// <response code="200">Árbol de categorías.</response>
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<CategoriaDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetTodas()
    {
        var categorias = await _categoriaService.GetTodasAsync();
        return Ok(categorias);
    }

    /// <summary>Obtiene una categoría por Id.</summary>
    /// <param name="id">Id de la categoría.</param>
    /// <response code="200">Categoría encontrada.</response>
    /// <response code="404">No existe la categoría.</response>
    [HttpGet("{id}")]
    [ProducesResponseType(typeof(CategoriaDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(int id)
    {
        var categoria = await _categoriaService.GetByIdAsync(id);
        if (categoria == null) return NotFound(new { exito = false, mensaje = "No se encontró el recurso solicitado." });
        return Ok(categoria);
    }

    /// <summary>Crea una categoría (solo admin).</summary>
    /// <remarks>
    /// Si se envía `categoriaPadreId`, se crea como subcategoría.
    ///
    /// Ejemplo:
    ///
    ///     POST /api/categorias
    ///     { "nombre": "Esmaltes semipermanentes", "categoriaPadreId": 1 }
    /// </remarks>
    /// <response code="201">Categoría creada.</response>
    /// <response code="400">Datos inválidos.</response>
    [HttpPost]
    [Authorize(Policy = "SoloAdmin")]
    [ProducesResponseType(typeof(CategoriaDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Crear([FromBody] CrearCategoriaDto dto)
    {
        var categoria = await _categoriaService.CrearAsync(dto);
        return CreatedAtAction(nameof(GetById), new { id = categoria.Id }, categoria);
    }

    /// <summary>Cambia el nombre de una categoría (solo admin).</summary>
    /// <param name="id">Id de la categoría.</param>
    /// <response code="200">Categoría actualizada.</response>
    /// <response code="400">Datos inválidos.</response>
    /// <response code="404">No existe la categoría.</response>
    [HttpPut("{id}")]
    [Authorize(Policy = "SoloAdmin")]
    [ProducesResponseType(typeof(CategoriaDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Actualizar(int id, [FromBody] ActualizarCategoriaDto dto)
    {
        var categoria = await _categoriaService.ActualizarAsync(id, dto.Nombre);
        return Ok(categoria);
    }

    /// <summary>Da de baja una categoría (baja lógica, solo admin).</summary>
    /// <remarks>
    /// No se borra de la base: queda con `activo = false` y deja de mostrarse.
    /// </remarks>
    /// <param name="id">Id de la categoría.</param>
    /// <response code="204">Categoría dada de baja.</response>
    /// <response code="400">No se puede eliminar (por ejemplo, tiene productos activos).</response>
    /// <response code="404">No existe la categoría.</response>
    [HttpDelete("{id}")]
    [Authorize(Policy = "SoloAdmin")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Eliminar(int id)
    {
        await _categoriaService.EliminarAsync(id);
        return NoContent();
    }
}
