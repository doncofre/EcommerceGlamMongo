using Glam.Services.DTOs.Reportes;

namespace Glam.Services.Interfaces;

public interface IReporteService
{
    /// <summary>Resumen rápido para el dashboard (ventas del día, semana, mes y alertas).</summary>
    Task<ResumenDashboardDto> GetResumenDashboardAsync();

    Task<ReporteVentasDto> GetReporteVentasAsync(DateTime desde, DateTime hasta);
    Task<IEnumerable<ProductoMasVendidoDto>> GetProductosMasVendidosAsync(DateTime desde, DateTime hasta, int top = 10);
    Task<ReporteIngresosPorMetodoPagoDto> GetIngresosPorMetodoPagoAsync(DateTime desde, DateTime hasta);

    /// <summary>Ranking paginado de TODOS los clientes ordenados por gasto total.</summary>
    Task<PaginaClientesDto> GetClientesRankingAsync(int pagina = 1, int porPagina = 20);

    /// <summary>Estadísticas filtrables por rango de fechas.</summary>
    Task<EstadisticasVentasDto> GetEstadisticasAsync(DateTime desde, DateTime hasta);

    /// <summary>Desglose mensual de ventas en un año.</summary>
    Task<List<VentaPorMesDto>> GetVentasAnualesAsync(int año);

    /// <summary>Desglose mensual de gastos (compras a proveedores) en un año.</summary>
    Task<GastosResumenDto> GetGastosAnualesAsync(int año);

    // Compatibilidad — mantener hasta migrar el frontend
    Task<IEnumerable<ClienteTopDto>> GetClientesTopAsync(int top = 10);
}
