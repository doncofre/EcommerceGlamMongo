using Glam.Services.DTOs.Descuentos;
using Glam.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Glam.API.Helpers;
using Glam.API.Swagger;

namespace Glam.API.Controllers;

/// <summary>
/// Descuentos automáticos y cupones.
/// Descuentos: CRUD solo admin, con baja física. Tipos: 1 Global, 2 Por categoría,
/// 3 Por tipo de cliente, 5 Por método de pago. Se aplica el mayor descuento disponible (no se acumulan);
/// el cupón se suma aparte.
/// </summary>
[ApiController]
[Produces("application/json")]
[Route("api/[controller]")]
public class DescuentosController : ControllerBase
{
    private readonly IDescuentoService _descuentoService;

    public DescuentosController(IDescuentoService descuentoService)
    {
        _descuentoService = descuentoService;
    }

    /// <summary>Valida un cupón de descuento (público).</summary>
    /// <param name="codigo">Código del cupón, por ejemplo GLAM10.</param>
    /// <response code="200">Cupón válido y vigente.</response>
    /// <response code="404">Cupón inválido, vencido o sin usos disponibles.</response>
    [HttpGet("cupones/validar/{codigo}")]
    [ProducesResponseType(typeof(CuponDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ValidarCupon(string codigo)
    {
        var cupon = await _descuentoService.ValidarCuponAsync(codigo);
        if (cupon == null) return NotFound(new { mensaje = "Cupón inválido o expirado." });
        return Ok(cupon);
    }

    /// <summary>Calcula el mejor descuento aplicable a una compra (público).</summary>
    /// <remarks>
    /// Evalúa los descuentos vigentes (global, por categoría, por tipo de cliente y por método de pago)
    /// y devuelve el mayor, más el cupón si se envía.
    /// </remarks>
    /// <response code="200">Resultado del cálculo.</response>
    /// <response code="400">Datos inválidos.</response>
    [HttpPost("calcular")]
    [ProducesResponseType(typeof(ResultadoDescuentoDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Calcular([FromBody] CalcularDescuentoDto dto)
    {
        var resultado = await _descuentoService.CalcularDescuentoAsync(dto);
        return Ok(resultado);
    }

    // --- Gestión de descuentos (solo admin) ---

    /// <summary>Lista los descuentos activos, con paginación opcional (solo admin).</summary>
    /// <remarks>
    /// - Sin `page` ni `limit`: devuelve todos (array).
    /// - Con `page` y/o `limit`: devuelve `{ items, totalItems, pagina, porPagina, totalPaginas, page, limit, total, totalPages }`,
    ///   del más nuevo al más antiguo.
    ///
    /// Ejemplo:
    ///
    ///     GET /api/descuentos?page=1&amp;limit=10
    /// </remarks>
    /// <param name="page">Página (desde 1). Default 1 si se envía limit.</param>
    /// <param name="limit">Descuentos por página (1 a 100). Default 10 si se envía page.</param>
    /// <response code="200">Lista completa (array) o página de descuentos.</response>
    /// <response code="400">Parámetros de paginación inválidos.</response>
    [HttpGet]
    [Authorize(Policy = "SoloAdmin")]
    [ProducesResponseType(typeof(PaginaApiResponse<DescuentoDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetTodos([FromQuery] int? page, [FromQuery] int? limit)
    {
        var descuentos = await _descuentoService.GetTodosAsync();
        if (page == null && limit == null) return Ok(descuentos);

        var error = Paginacion.Validar(page ?? 1, limit ?? 10);
        if (error != null) return BadRequest(new { exito = false, mensaje = error });

        return Ok(Paginacion.Paginar(descuentos.OrderByDescending(d => d.Id), page ?? 1, limit ?? 10));
    }

    /// <summary>Obtiene un descuento por Id (solo admin).</summary>
    /// <param name="id">Id del descuento.</param>
    /// <response code="200">Descuento encontrado.</response>
    /// <response code="404">No existe el descuento.</response>
    [HttpGet("{id:int}")]
    [Authorize(Policy = "SoloAdmin")]
    [ProducesResponseType(typeof(DescuentoDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(int id)
    {
        var descuento = (await _descuentoService.GetTodosAsync()).FirstOrDefault(d => d.Id == id);
        if (descuento == null)
            return NotFound(new { exito = false, mensaje = $"No existe el descuento {id}." });
        return Ok(descuento);
    }

    /// <summary>Crea un descuento (solo admin).</summary>
    /// <remarks>
    /// Completar solo el campo que corresponda al tipo: `categoriaId` (tipo 2), `tipoUsuarioId` (tipo 3)
    /// o `metodoPagoId` (tipo 5). Sin fechas = vigente sin vencimiento.
    ///
    /// Ejemplo:
    ///
    ///     POST /api/descuentos
    ///     { "descripcion": "Black Friday", "porcentaje": 15, "tipoDescuentoId": 1,
    ///       "fechaInicio": "2026-11-27T00:00:00Z", "fechaFin": "2026-11-30T23:59:59Z" }
    /// </remarks>
    /// <response code="201">Descuento creado.</response>
    /// <response code="400">Datos inválidos.</response>
    [HttpPost]
    [Authorize(Policy = "SoloAdmin")]
    [ProducesResponseType(typeof(DescuentoDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Crear([FromBody] CrearDescuentoDto dto)
    {
        var descuento = await _descuentoService.CrearAsync(dto);
        return CreatedAtAction(nameof(GetById), new { id = descuento.Id }, descuento);
    }

    /// <summary>Actualiza un descuento (solo admin).</summary>
    /// <param name="id">Id del descuento.</param>
    /// <response code="200">Descuento actualizado.</response>
    /// <response code="400">Datos inválidos.</response>
    /// <response code="404">No existe el descuento.</response>
    [HttpPut("{id}")]
    [Authorize(Policy = "SoloAdmin")]
    [ProducesResponseType(typeof(DescuentoDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Actualizar(int id, [FromBody] CrearDescuentoDto dto)
    {
        var descuento = await _descuentoService.ActualizarAsync(id, dto);
        return Ok(descuento);
    }

    /// <summary>Elimina un descuento (baja física, solo admin).</summary>
    /// <param name="id">Id del descuento.</param>
    /// <response code="204">Descuento eliminado.</response>
    /// <response code="404">No existe el descuento.</response>
    [HttpDelete("{id}")]
    [Authorize(Policy = "SoloAdmin")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Eliminar(int id)
    {
        await _descuentoService.EliminarAsync(id);
        return NoContent();
    }

    // --- Gestión de cupones (solo admin) ---

    /// <summary>Lista los cupones (solo admin).</summary>
    /// <response code="200">Cupones.</response>
    [HttpGet("cupones")]
    [Authorize(Policy = "SoloAdmin")]
    [ProducesResponseType(typeof(IEnumerable<CuponDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetCupones()
    {
        var cupones = await _descuentoService.GetTodosCuponesAsync();
        return Ok(cupones);
    }

    /// <summary>Crea un cupón (solo admin).</summary>
    /// <response code="201">Cupón creado.</response>
    /// <response code="400">Datos inválidos.</response>
    [HttpPost("cupones")]
    [Authorize(Policy = "SoloAdmin")]
    [ProducesResponseType(typeof(CuponDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CrearCupon([FromBody] CrearCuponDto dto)
    {
        var cupon = await _descuentoService.CrearCuponAsync(dto);
        return StatusCode(StatusCodes.Status201Created, cupon);
    }

    /// <summary>Elimina un cupón (baja física, solo admin).</summary>
    /// <param name="id">Id del cupón.</param>
    /// <response code="204">Cupón eliminado.</response>
    /// <response code="404">No existe el cupón.</response>
    [HttpDelete("cupones/{id}")]
    [Authorize(Policy = "SoloAdmin")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> EliminarCupon(int id)
    {
        await _descuentoService.EliminarCuponAsync(id);
        return NoContent();
    }
}
