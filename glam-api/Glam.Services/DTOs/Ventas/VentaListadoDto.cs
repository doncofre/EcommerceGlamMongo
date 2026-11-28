namespace Glam.Services.DTOs.Ventas;

public class VentaListadoDto
{
    public int Id { get; set; }
    public int? UsuarioId { get; set; }
    public DateTime FechaVenta { get; set; }
    public decimal Total { get; set; }
    public int EstadoVentaId { get; set; }
    public string EstadoVenta { get; set; } = null!;
    public bool EsVentaLocal { get; set; }
    public string? NombreCliente { get; set; }
    public int CantidadItems { get; set; }
}

public class VentaDetalleDto : VentaListadoDto
{
    public decimal Subtotal { get; set; }
    public decimal? DescuentoPrincipal { get; set; }
    public string? OrigenDescuento { get; set; }
    public decimal? DescuentoCupon { get; set; }
    public string? CodigoCupon { get; set; }
    public string? Observaciones { get; set; }
    public List<DetalleVentaDto> Detalles { get; set; } = new();
    public List<PagoDto> Pagos { get; set; } = new();

    /// <summary>Información del envío. Null si es venta local o sin dirección asignada.</summary>
    public EnvioDto? Envio { get; set; }
}

public class EnvioDto
{
    public int Id { get; set; }
    public int EstadoEnvioId { get; set; }
    public string EstadoEnvio { get; set; } = null!;
    public string? NroSeguimiento { get; set; }
    public DateTime? FechaEstimada { get; set; }
    public DateTime? FechaEntrega { get; set; }

    // Dirección de destino
    public string? Calle { get; set; }
    public string? Ciudad { get; set; }
    public string? Provincia { get; set; }
    public string? CodigoPostal { get; set; }
    public string? Piso { get; set; }
}

public class DetalleVentaDto
{
    public int? ProductoId { get; set; }
    public string? NombreProducto { get; set; }
    public int Cantidad { get; set; }
    public decimal PrecioVenta { get; set; }
    public decimal? Descuento { get; set; }
    public decimal Subtotal { get; set; }
}

public class PagoDto
{
    public int Id { get; set; }
    public string MetodoPago { get; set; } = null!;
    public string EstadoPago { get; set; } = null!;
    public decimal Monto { get; set; }
    public DateTime FechaPago { get; set; }
}
