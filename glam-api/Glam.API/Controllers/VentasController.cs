using Glam.Services.DTOs.Ventas;
using Glam.Services.Interfaces;
using Glam.Services.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Glam.API.Swagger;

namespace Glam.API.Controllers;

/// <summary>
/// Ventas: pedidos online del cliente y ventas presenciales (punto de venta).
/// Estados: 1 Pendiente, 2 Completada, 3 Cancelada, 4 Reembolsada.
/// </summary>
[ApiController]
[Produces("application/json")]
[Route("api/[controller]")]
[Authorize]
public class VentasController : ControllerBase
{
    private readonly IVentaService _ventaService;

    public VentasController(IVentaService ventaService)
    {
        _ventaService = ventaService;
    }

    /// <summary>Historial de pedidos del usuario autenticado.</summary>
    /// <remarks>
    /// También disponible como `GET /api/ventas/mis-ventas`. Sin `pagina` devuelve el array completo;
    /// con `pagina` devuelve una página `{ items, totalItems, pagina, porPagina, totalPaginas }`.
    /// </remarks>
    /// <param name="pagina">Página (opcional, desde 1).</param>
    /// <param name="porPagina">Pedidos por página (default 15).</param>
    /// <response code="200">Pedidos del usuario.</response>
    [HttpGet("mis-pedidos")]
    [HttpGet("mis-ventas")]  // alias para compatibilidad con el frontend
    [ProducesResponseType(typeof(IEnumerable<VentaListadoDto>), StatusCodes.Status200OK)]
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

    /// <summary>Obtiene una venta con su detalle.</summary>
    /// <remarks>
    /// También disponible como `GET /api/ventas/{id}/detalle`. Un admin ve cualquier venta;
    /// un cliente solo las propias (403 si no es suya).
    /// </remarks>
    /// <param name="id">Id de la venta.</param>
    /// <response code="200">Venta encontrada.</response>
    /// <response code="403">La venta es de otro usuario.</response>
    /// <response code="404">No existe la venta.</response>
    [HttpGet("{id}")]
    [HttpGet("{id}/detalle")]  // alias para compatibilidad con el frontend de usuario
    [ProducesResponseType(typeof(VentaDetalleDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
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

    /// <summary>Lista ventas de un período, paginadas (solo admin).</summary>
    /// <param name="desde">Fecha inicial (UTC). Por defecto: hace un año.</param>
    /// <param name="hasta">Fecha final (UTC). Por defecto: mañana.</param>
    /// <param name="estadoId">Filtra por estado (1 Pendiente, 2 Completada, 3 Cancelada, 4 Reembolsada).</param>
    /// <param name="pagina">Página (desde 1).</param>
    /// <param name="porPagina">Ventas por página.</param>
    /// <response code="200">Página de ventas.</response>
    [HttpGet]
    [Authorize(Policy = "SoloAdmin")]
    [ProducesResponseType(typeof(PaginaResponse<VentaListadoDto>), StatusCodes.Status200OK)]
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

    /// <summary>Últimas ventas para el dashboard (solo admin).</summary>
    /// <param name="cantidad">Cantidad de ventas (default 10).</param>
    /// <response code="200">Últimas ventas.</response>
    [HttpGet("ultimas")]
    [Authorize(Policy = "SoloAdmin")]
    [ProducesResponseType(typeof(IEnumerable<VentaListadoDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetUltimas([FromQuery] int cantidad = 10)
    {
        var ventas = await _ventaService.GetUltimasAsync(cantidad);
        return Ok(ventas);
    }

    /// <summary>Crea una venta.</summary>
    /// <remarks>
    /// Venta online (`esVentaLocal = false`): requiere sesión y queda asociada al usuario.
    /// Venta presencial (`esVentaLocal = true`): uso del punto de venta interno.
    /// Descuenta stock y aplica el mejor descuento vigente más el cupón, si se envía.
    /// </remarks>
    /// <response code="201">Venta creada.</response>
    /// <response code="400">Datos inválidos o stock insuficiente.</response>
    /// <response code="401">Venta online sin sesión.</response>
    [HttpPost]
    [AllowAnonymous]
    [ProducesResponseType(typeof(VentaDetalleDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status401Unauthorized)]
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

    /// <summary>Cambia el estado de una venta (solo admin).</summary>
    /// <remarks>
    /// El body es el Id del estado como número: `2`.
    /// </remarks>
    /// <param name="id">Id de la venta.</param>
    /// <param name="nuevoEstadoId">1 Pendiente, 2 Completada, 3 Cancelada o 4 Reembolsada.</param>
    /// <response code="200">Venta actualizada.</response>
    /// <response code="400">Datos inválidos.</response>
    /// <response code="404">No existe la venta.</response>
    [HttpPatch("{id}/estado")]
    [Authorize(Policy = "SoloAdmin")]
    [ProducesResponseType(typeof(VentaDetalleDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CambiarEstado(int id, [FromBody] int nuevoEstadoId)
    {
        var usuarioId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        var venta = await _ventaService.CambiarEstadoAsync(id, nuevoEstadoId, usuarioId);
        return Ok(venta);
    }

    /// <summary>Cancela una venta (estado 3, solo admin).</summary>
    /// <param name="id">Id de la venta.</param>
    /// <param name="dto">Motivo opcional.</param>
    /// <response code="200">Venta cancelada.</response>
    ///     /// <response code="404">No existe la venta.</response>
    [HttpPatch("{id}/cancelar")]
    [Authorize(Policy = "SoloAdmin")]
    [ProducesResponseType(typeof(VentaDetalleDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Cancelar(int id, [FromBody] CancelarVentaDto? dto = null)
    {
        var usuarioId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        var venta = await _ventaService.CambiarEstadoAsync(id, 3, usuarioId); // 3 = Cancelada
        // dto.Motivo disponible para futuro uso (logs, notificaciones al cliente, etc.)
        return Ok(venta);
    }

    /// <summary>Marca una venta como completada (solo admin).</summary>
    /// <param name="id">Id de la venta.</param>
    /// <response code="200">Venta completada.</response>
    ///     /// <response code="404">No existe la venta.</response>
    [HttpPatch("{id}/completar")]
    [Authorize(Policy = "SoloAdmin")]
    [ProducesResponseType(typeof(VentaDetalleDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Completar(int id)
    {
        var usuarioId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        var venta = await _ventaService.CambiarEstadoAsync(id, 2, usuarioId); // 2 = Completada
        return Ok(venta);
    }

    /// <summary>Marca una venta como reembolsada (solo admin).</summary>
    /// <param name="id">Id de la venta.</param>
    /// <response code="200">Venta reembolsada.</response>
    ///     /// <response code="404">No existe la venta.</response>
    [HttpPatch("{id}/reembolsar")]
    [Authorize(Policy = "SoloAdmin")]
    [ProducesResponseType(typeof(VentaDetalleDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Reembolsar(int id)
    {
        var usuarioId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        var venta = await _ventaService.CambiarEstadoAsync(id, 4, usuarioId); // 4 = Reembolsada
        return Ok(venta);
    }

    /// <summary>Actualiza el estado del envío de una venta (solo admin).</summary>
    /// <remarks>
    /// Estados de envío: 1 Preparando, 2 Despachado, 3 Entregado, 4 Cancelado.
    /// </remarks>
    /// <param name="id">Id de la venta.</param>
    /// <response code="200">Envío actualizado.</response>
    /// <response code="400">Datos inválidos.</response>
    /// <response code="404">No existe la venta o el envío.</response>
    [HttpPatch("{id}/envio/estado")]
    [Authorize(Policy = "SoloAdmin")]
    [ProducesResponseType(typeof(VentaDetalleDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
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
