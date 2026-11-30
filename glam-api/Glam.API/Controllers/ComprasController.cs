using Glam.Services.DTOs.Compras;
using Glam.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Glam.API.Swagger;

namespace Glam.API.Controllers;

/// <summary>
/// Compras a proveedores (ingreso de mercadería). Solo admin.
/// Al registrar una compra se suma el stock de los productos.
/// </summary>
[ApiController]
[Produces("application/json")]
[Route("api/[controller]")]
[Authorize(Policy = "SoloAdmin")]
public class ComprasController : ControllerBase
{
    private readonly ICompraService _compraService;

    public ComprasController(ICompraService compraService)
    {
        _compraService = compraService;
    }

    /// <summary>Lista las compras de un período, paginadas.</summary>
    /// <param name="desde">Fecha inicial (UTC). Por defecto: hace un año.</param>
    /// <param name="hasta">Fecha final (UTC). Por defecto: mañana.</param>
    /// <param name="pagina">Página (desde 1).</param>
    /// <param name="porPagina">Compras por página.</param>
    /// <response code="200">Página de compras, de la más reciente a la más antigua.</response>
    [HttpGet]
    [ProducesResponseType(typeof(PaginaResponse<CompraListadoDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetTodas(
        [FromQuery] DateTime? desde,
        [FromQuery] DateTime? hasta,
        [FromQuery] int pagina = 1,
        [FromQuery] int porPagina = 25)
    {
        var fechaDesde = desde ?? DateTime.UtcNow.AddYears(-1);
        var fechaHasta = hasta ?? DateTime.UtcNow.AddDays(1);

        var compras = await _compraService.GetPorPeriodoAsync(fechaDesde, fechaHasta);
        var lista = compras.OrderByDescending(c => c.FechaCompra).ToList();

        var totalItems = lista.Count;
        var totalPaginas = (int)Math.Ceiling(totalItems / (double)porPagina);
        var items = lista.Skip((pagina - 1) * porPagina).Take(porPagina).ToList();

        return Ok(new { items, totalItems, pagina, porPagina, totalPaginas });
    }

    /// <summary>Obtiene una compra con su detalle de productos.</summary>
    /// <param name="id">Id de la compra.</param>
    /// <response code="200">Compra encontrada.</response>
    /// <response code="404">No existe la compra.</response>
    [HttpGet("{id}")]
    [ProducesResponseType(typeof(CompraDetalleDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(int id)
    {
        var compra = await _compraService.GetByIdAsync(id);
        if (compra == null) return NotFound(new { exito = false, mensaje = "No se encontró el recurso solicitado." });
        return Ok(compra);
    }

    /// <summary>Registra una compra/ingreso de mercadería.</summary>
    /// <remarks>
    /// Suma el stock de cada producto y actualiza su costo. Si no se envía `fechaCompra`, se usa la fecha actual.
    /// </remarks>
    /// <response code="201">Compra registrada.</response>
    /// <response code="400">Datos inválidos.</response>
    /// <response code="404">Algún producto o proveedor no existe.</response>
    [HttpPost]
    [ProducesResponseType(typeof(CompraDetalleDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Crear([FromBody] CrearCompraDto dto)
    {
        var usuarioId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

        // Fecha de compra por defecto = ahora si no se envía
        if (dto.FechaCompra == default)
            dto.FechaCompra = DateTime.UtcNow;

        var compra = await _compraService.CrearManualAsync(dto, usuarioId);
        return CreatedAtAction(nameof(GetById), new { id = compra.Id }, compra);
    }
}
