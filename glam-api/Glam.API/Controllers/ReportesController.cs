using Glam.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Glam.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = "SoloAdmin")]
public class ReportesController : ControllerBase
{
    private readonly IReporteService _reporteService;

    public ReportesController(IReporteService reporteService)
    {
        _reporteService = reporteService;
    }

    /// <summary>Resumen rápido del dashboard: ventas del día, semana, mes y alertas.</summary>
    [HttpGet("dashboard")]
    public async Task<IActionResult> GetResumenDashboard()
    {
        var resumen = await _reporteService.GetResumenDashboardAsync();
        return Ok(resumen);
    }

    [HttpGet("ventas")]
    public async Task<IActionResult> GetReporteVentas(
        [FromQuery] DateTime desde, [FromQuery] DateTime hasta)
    {
        var reporte = await _reporteService.GetReporteVentasAsync(desde, hasta);
        return Ok(reporte);
    }

    /// <summary>
    /// Ventas agrupadas por período (dia/semana/mes) para gráficos del frontend.
    /// </summary>
    [HttpGet("ventas-por-periodo")]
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

    [HttpGet("productos-mas-vendidos")]
    public async Task<IActionResult> GetProductosMasVendidos(
        [FromQuery] DateTime desde, [FromQuery] DateTime hasta, [FromQuery] int top = 10)
    {
        var reporte = await _reporteService.GetProductosMasVendidosAsync(desde, hasta, top);
        return Ok(reporte);
    }

    [HttpGet("ingresos-por-metodo-pago")]
    public async Task<IActionResult> GetIngresosPorMetodoPago(
        [FromQuery] DateTime desde, [FromQuery] DateTime hasta)
    {
        var reporte = await _reporteService.GetIngresosPorMetodoPagoAsync(desde, hasta);
        return Ok(reporte);
    }

    /// <summary>Obtiene los clientes con mayor gasto total (compatibilidad).</summary>
    [HttpGet("clientes-top")]
    public async Task<IActionResult> GetClientesTop([FromQuery] int top = 10)
    {
        var clientes = await _reporteService.GetClientesTopAsync(top);
        return Ok(clientes);
    }

    /// <summary>Ranking paginado de TODOS los clientes ordenados por gasto total.</summary>
    [HttpGet("clientes-ranking")]
    public async Task<IActionResult> GetClientesRanking(
        [FromQuery] int pagina = 1,
        [FromQuery] int porPagina = 20)
    {
        var resultado = await _reporteService.GetClientesRankingAsync(pagina, porPagina);
        return Ok(resultado);
    }

    /// <summary>Estadísticas de ventas filtrables por rango de fechas.</summary>
    [HttpGet("estadisticas")]
    public async Task<IActionResult> GetEstadisticas(
        [FromQuery] DateTime? desde,
        [FromQuery] DateTime? hasta)
    {
        var fechaDesde = desde ?? DateTime.UtcNow.AddMonths(-1);
        var fechaHasta = hasta ?? DateTime.UtcNow;
        var stats = await _reporteService.GetEstadisticasAsync(fechaDesde, fechaHasta);
        return Ok(stats);
    }

    /// <summary>Ventas mensuales de un año completo (para gráficos anuales).</summary>
    [HttpGet("ventas-anuales")]
    public async Task<IActionResult> GetVentasAnuales([FromQuery] int? año)
    {
        var resultado = await _reporteService.GetVentasAnualesAsync(año ?? DateTime.UtcNow.Year);
        return Ok(resultado);
    }

    /// <summary>Gastos (compras a proveedores) mensuales de un año completo.</summary>
    [HttpGet("gastos-anuales")]
    public async Task<IActionResult> GetGastosAnuales([FromQuery] int? año)
    {
        var resultado = await _reporteService.GetGastosAnualesAsync(año ?? DateTime.UtcNow.Year);
        return Ok(resultado);
    }
}
