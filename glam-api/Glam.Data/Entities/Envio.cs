namespace Glam.Data.Entities;

/// <summary>
/// Representa el envío asociado a una venta.
/// Por ahora los envíos se gestionan mediante Uber Envíos o entrega personal,
/// por lo que el número de seguimiento puede no estar siempre disponible.
/// </summary>
public class Envio
{
    public int Id { get; set; }
    public int VentaId { get; set; }
    public int DireccionEnvioId { get; set; }
    public int EstadoEnvioId { get; set; }

    /// <summary>Número de seguimiento del servicio de envío. Null si es entrega en mano.</summary>
    public string? NroSeguimiento { get; set; }

    public DateTime? FechaEstimada { get; set; }
    public DateTime? FechaEntrega { get; set; }

    // --- Propiedades de navegación ---
    public Venta Venta { get; set; } = null!;
    public DireccionEnvio DireccionEnvio { get; set; } = null!;
    public TipoEstadoEnvio EstadoEnvio { get; set; } = null!;
}
