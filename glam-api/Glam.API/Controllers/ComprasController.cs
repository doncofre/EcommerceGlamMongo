using Glam.Services.DTOs.Compras;
using Glam.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Glam.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = "SoloAdmin")]
public class ComprasController : ControllerBase
{
    private readonly ICompraService _compraService;

    public ComprasController(ICompraService compraService)
    {
        _compraService = compraService;
    }

    /// <summary>Lista historial de compras/ingresos con paginación.</summary>
    [HttpGet]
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

    /// <summary>Obtiene el detalle de una compra específica.</summary>
    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(int id)
    {
        var compra = await _compraService.GetByIdAsync(id);
        if (compra == null) return NotFound(new { exito = false, mensaje = "No se encontró el recurso solicitado." });
        return Ok(compra);
    }

    /// <summary>Registra una nueva compra/ingreso de mercadería.</summary>
    [HttpPost]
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
