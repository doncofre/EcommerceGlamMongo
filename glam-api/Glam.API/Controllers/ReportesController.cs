using Glam.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Glam.Services.DTOs.Reportes;
using Glam.API.Swagger;

namespace Glam.API.Controllers;

/// <summary>
/// Reportes y estadísticas para el panel de administración. Solo admin.
/// </summary>
[ApiController]
[Produces("application/json")]
[Route("api/[controller]")]
[Authorize(Policy = "SoloAdmin")]
public class ReportesController : ControllerBase
{
    private readonly IReporteService _reporteService;

    public ReportesController(IReporteService reporteService)
    {
        _reporteService = reporteService;
    }

    /// <summary>Resumen del dashboard: ventas del día, la semana y el mes, y alertas de stock.</summary>
    /// <response code="200">Resumen.</response>
    [HttpGet("dashboard")]
    [ProducesResponseType(typeof(ResumenDashboardDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetResumenDashboard()
    {
        var resumen = await _reporteService.GetResumenDashboardAsync();
        return Ok(resumen);
    }

    /// <summary>Totales de ventas de un período.</summary>
    /// <param name="desde">Fecha inicial (UTC).</param>
    /// <param name="hasta">Fecha final (UTC).</param>
    /// <response code="200">Reporte de ventas.</response>
    [HttpGet("ventas")]
    [ProducesResponseType(typeof(ReporteVentasDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetReporteVentas(
        [FromQuery] DateTime desde, [FromQuery] DateTime hasta)
    {
        var reporte = await _reporteService.GetReporteVentasAsync(desde, hasta);
        return Ok(reporte);
    }

    /// <summary>Ventas agrupadas por período para gráficos.</summary>
    /// <remarks>
    /// Por ahora devuelve un único punto con el total del rango.
    /// </remarks>
    /// <param name="fechaDesde">Fecha inicial (UTC).</param>
    /// <param name="fechaHasta">Fecha final (UTC).</param>
    /// <param name="agrupacion">dia (default), semana o mes.</param>
    /// <response code="200">Serie de ventas.</response>
    [HttpGet("ventas-por-periodo")]
    [ProducesResponseType(typeof(IEnumerable<VentasPorPeriodoResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetVentasPorPeriodo(
        [FromQuery] DateTime fechaDesde,
        [FromQuery] DateTime fechaHasta,
        [FromQuery] string agrupacion = "dia")
    {
        var reporte = await _reporteService.GetReporteVentasAsync(fechaDesde, fechaHasta);
        // Por ahora devolvemos el resumen — en el futuro se puede implementar la agrupación real
        return Ok(new[]
        {
            new
            {
                fecha = fechaDesde.ToString("yyyy-MM-dd"),
                totalVentas = reporte.TotalVentas,
                montoTotal = reporte.TotalIngresos
            }
        });
    }

    /// <summary>Ranking de productos más vendidos en un período.</summary>
    /// <param name="desde">Fecha inicial (UTC).</param>
    /// <param name="hasta">Fecha final (UTC).</param>
    /// <param name="top">Cantidad de productos (default 10).</param>
    /// <response code="200">Productos más vendidos.</response>
    [HttpGet("productos-mas-vendidos")]
    [ProducesResponseType(typeof(IEnumerable<ProductoMasVendidoDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetProductosMasVendidos(
        [FromQuery] DateTime desde, [FromQuery] DateTime hasta, [FromQuery] int top = 10)
    {
        var reporte = await _reporteService.GetProductosMasVendidosAsync(desde, hasta, top);
        return Ok(reporte);
    }

    /// <summary>Ingresos de un período agrupados por método de pago.</summary>
    /// <param name="desde">Fecha inicial (UTC).</param>
    /// <param name="hasta">Fecha final (UTC).</param>
    /// <response code="200">Ingresos por método de pago.</response>
    [HttpGet("ingresos-por-metodo-pago")]
    [ProducesResponseType(typeof(ReporteIngresosPorMetodoPagoDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetIngresosPorMetodoPago(
        [FromQuery] DateTime desde, [FromQuery] DateTime hasta)
    {
        var reporte = await _reporteService.GetIngresosPorMetodoPagoAsync(desde, hasta);
        return Ok(reporte);
    }

    /// <summary>Clientes con mayor gasto total.</summary>
    /// <param name="top">Cantidad de clientes (default 10).</param>
    /// <response code="200">Clientes top.</response>
    [HttpGet("clientes-top")]
    [ProducesResponseType(typeof(IEnumerable<ClienteTopDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetClientesTop([FromQuery] int top = 10)
    {
        var clientes = await _reporteService.GetClientesTopAsync(top);
        return Ok(clientes);
    }

    /// <summary>Ranking paginado de todos los clientes por gasto total.</summary>
    /// <param name="pagina">Página (desde 1).</param>
    /// <param name="porPagina">Clientes por página (default 20).</param>
    /// <response code="200">Página del ranking.</response>
    [HttpGet("clientes-ranking")]
    [ProducesResponseType(typeof(PaginaClientesDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetClientesRanking(
        [FromQuery] int pagina = 1,
        [FromQuery] int porPagina = 20)
    {
        var resultado = await _reporteService.GetClientesRankingAsync(pagina, porPagina);
        return Ok(resultado);
    }

    /// <summary>Estadísticas de ventas de un rango de fechas.</summary>
    /// <param name="desde">Fecha inicial (UTC). Por defecto: hace un mes.</param>
    /// <param name="hasta">Fecha final (UTC). Por defecto: ahora.</param>
    /// <response code="200">Estadísticas.</response>
    [HttpGet("estadisticas")]
    [ProducesResponseType(typeof(EstadisticasVentasDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetEstadisticas(
        [FromQuery] DateTime? desde,
        [FromQuery] DateTime? hasta)
    {
        var fechaDesde = desde ?? DateTime.UtcNow.AddMonths(-1);
        var fechaHasta = hasta ?? DateTime.UtcNow;
        var stats = await _reporteService.GetEstadisticasAsync(fechaDesde, fechaHasta);
        return Ok(stats);
    }

    /// <summary>Ventas mes a mes de un año.</summary>
    /// <param name="año">Año (por defecto, el actual).</param>
    /// <response code="200">Ventas por mes.</response>
    [HttpGet("ventas-anuales")]
    [ProducesResponseType(typeof(List<VentaPorMesDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetVentasAnuales([FromQuery] int? año)
    {
        var resultado = await _reporteService.GetVentasAnualesAsync(año ?? DateTime.UtcNow.Year);
        return Ok(resultado);
    }

    /// <summary>Gastos (compras a proveedores) mes a mes de un año.</summary>
    /// <param name="año">Año (por defecto, el actual).</param>
    /// <response code="200">Gastos por mes.</response>
    [HttpGet("gastos-anuales")]
    [ProducesResponseType(typeof(GastosResumenDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetGastosAnuales([FromQuery] int? año)
    {
        var resultado = await _reporteService.GetGastosAnualesAsync(año ?? DateTime.UtcNow.Year);
        return Ok(resultado);
    }
}
