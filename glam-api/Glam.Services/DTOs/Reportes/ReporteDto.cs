namespace Glam.Services.DTOs.Reportes;

/// <summary>Resumen general para el widget del Dashboard de administración.</summary>
public class ResumenDashboardDto
{
    public decimal VentasHoy { get; set; }
    public decimal VentasSemana { get; set; }
    public decimal VentasMes { get; set; }
    public decimal TicketPromedio { get; set; }
    public int VentasPendientes { get; set; }
    public int ProductosSinStock { get; set; }
}

public class ReporteVentasDto
{
    public DateTime Desde { get; set; }
    public DateTime Hasta { get; set; }
    public int TotalVentas { get; set; }
    public decimal TotalIngresos { get; set; }
    public decimal PromedioVenta { get; set; }
    public int VentasCanceladas { get; set; }
}

public class ProductoMasVendidoDto
{
    public int ProductoId { get; set; }
    public string? Nombre { get; set; }
    public string? Marca { get; set; }
    public int CantidadVendida { get; set; }
    public decimal TotalGenerado { get; set; }
}

public class ReporteIngresosPorMetodoPagoDto
{
    public List<IngresoMetodoPagoDto> Ingresos { get; set; } = new();
}

public class IngresoMetodoPagoDto
{
    public string MetodoPago { get; set; } = null!;
    public decimal Total { get; set; }
    public int CantidadTransacciones { get; set; }
}

public class ClienteTopDto
{
    public int UsuarioId { get; set; }
    public string Nombre { get; set; } = null!;
    public string Email { get; set; } = null!;
    public int CantidadCompras { get; set; }
    public decimal TotalGastado { get; set; }
}

public class PaginaClientesDto
{
    public List<ClienteTopDto> Items { get; set; } = new();
    public int TotalItems { get; set; }
    public int Pagina { get; set; }
    public int PorPagina { get; set; }
    public int TotalPaginas { get; set; }
}

public class EstadisticasVentasDto
{
    public DateTime Desde { get; set; }
    public DateTime Hasta { get; set; }
    public int TotalVentas { get; set; }
    public decimal MontoTotal { get; set; }
    public decimal TicketPromedio { get; set; }
    public int VentasCompletadas { get; set; }
    public int VentasPendientes { get; set; }
    public int VentasCanceladas { get; set; }
    public List<VentaPorMetodoPagoDto> PorMetodoPago { get; set; } = new();
    public List<VentaPorMesDto> PorMes { get; set; } = new();
}

public class VentaPorMetodoPagoDto
{
    public string MetodoPago { get; set; } = null!;
    public int CantidadVentas { get; set; }
    public decimal Monto { get; set; }
}

public class VentaPorMesDto
{
    public int Año { get; set; }
    public int Mes { get; set; }
    public string NombreMes { get; set; } = null!;
    public int CantidadVentas { get; set; }
    public decimal MontoTotal { get; set; }
}

public class GastosResumenDto
{
    public int Año { get; set; }
    public decimal TotalAnual { get; set; }
    public List<GastoPorMesDto> PorMes { get; set; } = new();
}

public class GastoPorMesDto
{
    public int Mes { get; set; }
    public string NombreMes { get; set; } = null!;
    public decimal Total { get; set; }
    public int CantidadCompras { get; set; }
}
