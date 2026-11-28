using Glam.Services.DTOs.Ventas;
using Glam.Services.Interfaces;
using Glam.Services.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Glam.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class VentasController : ControllerBase
{
    private readonly IVentaService _ventaService;

    public VentasController(IVentaService ventaService)
    {
        _ventaService = ventaService;
    }

    /// <summary>Obtiene el historial de ventas del usuario logueado.</summary>
    /// <param name="pagina">Página (solo mobile). Si no se envía, devuelve el array completo (web).</param>
    /// <param name="porPagina">Items por página (solo mobile). Default 15.</param>
    [HttpGet("mis-pedidos")]
    [HttpGet("mis-ventas")]  // alias para compatibilidad con el frontend
    public async Task<IActionResult> GetMisPedidos(
        [FromQuery] int? pagina,
        [FromQuery] int porPagina = 15)
    {
        var usuarioId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        var ventas = (await _ventaService.GetPorUsuarioAsync(usuarioId)).ToList();

        // Si se pide paginación (mobile), devolver objeto con metadata.
        // Si no (web), devolver el array completo para no romper el frontend existente.
        if (pagina.HasValue)
        {
            var totalItems = ventas.Count;
            var totalPaginas = (int)Math.Ceiling(totalItems / (double)porPagina);
            var items = ventas.Skip((pagina.Value - 1) * porPagina).Take(porPagina).ToList();
            return Ok(new { items, totalItems, pagina = pagina.Value, porPagina, totalPaginas });
        }

        return Ok(ventas);
    }

    /// <summary>Obtiene el detalle de una venta específica.</summary>
    /// Admins y empleados pueden ver cualquier venta.
    /// Clientes solo pueden ver sus propias ventas.
    [HttpGet("{id}")]
    [HttpGet("{id}/detalle")]  // alias para compatibilidad con el frontend de usuario
    public async Task<IActionResult> GetById(int id)
    {
        var venta = await _ventaService.GetByIdAsync(id);
        if (venta == null) return NotFound(new { exito = false, mensaje = "No se encontró el recurso solicitado." });

        // Verificar propiedad si el usuario no es admin/empleado
        var esAdmin = User.IsInRole(Glam.Data.Entities.Roles.Admin);
        if (!esAdmin)
        {
            var claim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (claim == null || !int.TryParse(claim.Value, out var usuarioId) || venta.UsuarioId != usuarioId)
                return Forbid();
        }

        return Ok(venta);
    }

    /// <summary>Lista ventas con filtros opcionales y paginación (solo admin/empleado).</summary>
    [HttpGet]
    [Authorize(Policy = "SoloAdmin")]
    public async Task<IActionResult> GetTodas(
        [FromQuery] DateTime? desde,
        [FromQuery] DateTime? hasta,
        [FromQuery] int? estadoId,
        [FromQuery] int pagina = 1,
        [FromQuery] int porPagina = 25)
    {
        var fechaDesde = desde ?? DateTime.UtcNow.AddYears(-1);
        var fechaHasta = hasta ?? DateTime.UtcNow.AddDays(1);

        var ventas = await _ventaService.GetPorPeriodoAsync(fechaDesde, fechaHasta);

        if (estadoId.HasValue)
            ventas = ventas.Where(v => v.EstadoVentaId == estadoId.Value);

        var lista = ventas.OrderByDescending(v => v.FechaVenta).ToList();
        var totalItems = lista.Count;
        var totalPaginas = (int)Math.Ceiling(totalItems / (double)porPagina);
        var items = lista.Skip((pagina - 1) * porPagina).Take(porPagina).ToList();

        return Ok(new { items, totalItems, pagina, porPagina, totalPaginas });
    }

    /// <summary>Obtiene las últimas ventas para el panel admin.</summary>
    [HttpGet("ultimas")]
    [Authorize(Policy = "SoloAdmin")]
    public async Task<IActionResult> GetUltimas([FromQuery] int cantidad = 10)
    {
        var ventas = await _ventaService.GetUltimasAsync(cantidad);
        return Ok(ventas);
    }

    /// <summary>Crea una nueva venta.</summary>
    /// Ventas presenciales (EsVentaLocal=true): permitidas sin autenticación (uso interno del POS).
    /// Ventas online (EsVentaLocal=false): requieren usuario autenticado para asociar la orden.
    [HttpPost]
    [AllowAnonymous]
    public async Task<IActionResult> Crear([FromBody] CrearVentaDto dto)
    {
        int? usuarioId = null;
        var claim = User.FindFirst(ClaimTypes.NameIdentifier);
        if (claim != null)
            usuarioId = int.Parse(claim.Value);

        // Ventas online requieren autenticación
        if (!dto.EsVentaLocal && usuarioId == null)
            return Unauthorized(new { mensaje = "Debés iniciar sesión para realizar una compra online." });

        var venta = await _ventaService.CrearAsync(dto, usuarioId);
        return CreatedAtAction(nameof(GetById), new { id = venta.Id }, venta);
    }

    /// <summary>Cambia el estado de una venta (solo admin/empleado).</summary>
    [HttpPatch("{id}/estado")]
    [Authorize(Policy = "SoloAdmin")]
    public async Task<IActionResult> CambiarEstado(int id, [FromBody] int nuevoEstadoId)
    {
        var usuarioId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        var venta = await _ventaService.CambiarEstadoAsync(id, nuevoEstadoId, usuarioId);
        return Ok(venta);
    }

    /// <summary>Cancela una venta (equivale a CambiarEstado con estadoId=3).</summary>
    [HttpPatch("{id}/cancelar")]
    [Authorize(Policy = "SoloAdmin")]
    public async Task<IActionResult> Cancelar(int id, [FromBody] CancelarVentaDto? dto = null)
    {
        var usuarioId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        var venta = await _ventaService.CambiarEstadoAsync(id, 3, usuarioId); // 3 = Cancelada
        // dto.Motivo disponible para futuro uso (logs, notificaciones al cliente, etc.)
        return Ok(venta);
    }

    /// <summary>Completa una venta (equivale a CambiarEstado con estadoId=2).</summary>
    [HttpPatch("{id}/completar")]
    [Authorize(Policy = "SoloAdmin")]
    public async Task<IActionResult> Completar(int id)
    {
        var usuarioId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        var venta = await _ventaService.CambiarEstadoAsync(id, 2, usuarioId); // 2 = Completada
        return Ok(venta);
    }

    /// <summary>Reembolsa una venta (equivale a CambiarEstado con estadoId=4).</summary>
    [HttpPatch("{id}/reembolsar")]
    [Authorize(Policy = "SoloAdmin")]
    public async Task<IActionResult> Reembolsar(int id)
    {
        var usuarioId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        var venta = await _ventaService.CambiarEstadoAsync(id, 4, usuarioId); // 4 = Reembolsada
        return Ok(venta);
    }

    /// <summary>
    /// Actualiza el estado del envío de una venta.
    /// EstadoEnvioId: 1=Preparando, 2=Despachado, 3=Entregado, 4=Cancelado
    /// </summary>
    [HttpPatch("{id}/envio/estado")]
    [Authorize(Policy = "SoloAdmin")]
    public async Task<IActionResult> ActualizarEstadoEnvio(int id, [FromBody] ActualizarEstadoEnvioDto dto)
    {
        try
        {
            var venta = await _ventaService.ActualizarEstadoEnvioAsync(id, dto);
            return Ok(venta);
        }
        catch (NotFoundException ex)
        {
            return NotFound(new { mensaje = ex.Message });
        }
    }
}

/// <summary>DTO opcional para el endpoint de cancelación. Permite registrar un motivo.</summary>
public record CancelarVentaDto(string? Motivo);
