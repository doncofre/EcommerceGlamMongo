namespace Glam.Services.DTOs.Ventas;

public class ActualizarEstadoEnvioDto
{
    /// <summary>
    /// 1 = Preparando, 2 = Despachado, 3 = Entregado, 4 = Cancelado
    /// </summary>
    public int EstadoEnvioId { get; set; }

    /// <summary>Número de seguimiento del servicio de envío (opcional).</summary>
    public string? NroSeguimiento { get; set; }

    /// <summary>Fecha estimada de entrega (opcional).</summary>
    public DateTime? FechaEstimada { get; set; }
}
