using Glam.Services.DTOs.Productos;
using Glam.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Glam.API.Helpers;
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

    /// <summary>Lista las categorías activas en forma de árbol, con paginación opcional.</summary>
    /// <remarks>
    /// Cada categoría trae sus `subcategorias` (anidadas a cualquier profundidad).
    /// El campo `descripcion` es interno: solo aparece si quien consulta tiene rol admin.
    ///
    /// - Sin `page` ni `limit`: devuelve el árbol completo (array).
    /// - Con `page` y/o `limit`: pagina las categorías raíz (cada una con sus subcategorías) y devuelve
    ///   `{ items, totalItems, pagina, porPagina, totalPaginas, page, limit, total, totalPages }`.
    ///
    /// Ejemplo:
    ///
    ///     GET /api/categorias?page=1&amp;limit=5
    /// </remarks>
    /// <param name="page">Página (desde 1). Default 1 si se envía limit.</param>
    /// <param name="limit">Categorías raíz por página (1 a 100). Default 10 si se envía page.</param>
    /// <response code="200">Árbol completo (array) o página de categorías raíz.</response>
    /// <response code="400">Parámetros de paginación inválidos.</response>
    [HttpGet]
    [ProducesResponseType(typeof(PaginaApiResponse<CategoriaDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetTodas([FromQuery] int? page, [FromQuery] int? limit)
    {
        var categorias = OcultarDescripcionSiNoEsAdmin(await _categoriaService.GetTodasAsync());
        if (page == null && limit == null) return Ok(categorias);

        var error = Paginacion.Validar(page ?? 1, limit ?? 10);
        if (error != null) return BadRequest(new { exito = false, mensaje = error });

        return Ok(Paginacion.Paginar(categorias, page ?? 1, limit ?? 10));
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
        return Ok(OcultarDescripcionSiNoEsAdmin(new[] { categoria }).First());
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

    /// <summary>Cambia el nombre y la descripción de una categoría (solo admin).</summary>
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
        var categoria = await _categoriaService.ActualizarAsync(id, dto.Nombre, dto.Descripcion);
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

    /// <summary>
    /// La descripción es interna: solo la ve el admin. Para visitantes y usuarios con rol user
    /// se quita del árbol completo (incluidas las subcategorías), así la tienda no cambia.
    /// </summary>
    private List<CategoriaDto> OcultarDescripcionSiNoEsAdmin(IEnumerable<CategoriaDto> categorias)
    {
        var lista = categorias.ToList();
        if (User.IsInRole(Glam.Data.Entities.Roles.Admin)) return lista;

        void Quitar(IEnumerable<CategoriaDto> nodos)
        {
            foreach (var c in nodos)
            {
                c.Descripcion = null;
                Quitar(c.Subcategorias);
            }
        }
        Quitar(lista);
        return lista;
    }
}
