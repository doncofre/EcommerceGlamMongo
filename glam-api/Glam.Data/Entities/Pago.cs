namespace Glam.Data.Entities;

/// <summary>
/// Representa el pago realizado para una venta.
/// Para pagos con Mercado Pago: el flujo es crear una preferencia, redirigir al usuario
/// a MP, y MP notifica el resultado mediante webhook. Por eso se guardan los IDs externos.
/// </summary>
public class Pago
{
    public int Id { get; set; }
    public int VentaId { get; set; }
    public int MetodoPagoId { get; set; }
    public int EstadoPagoId { get; set; }
    public decimal Monto { get; set; }
    public DateTime FechaPago { get; set; }

    /// <summary>
    /// ID de la transacción generado por Mercado Pago u otro gateway.
    /// Se usa para identificar el pago en la plataforma externa.
    /// </summary>
    public string? TransaccionExternaId { get; set; }

    /// <summary>
    /// ID que nosotros le enviamos a Mercado Pago para rastrear el pago.
    /// Generalmente es el ID de la venta o un identificador único propio.
    /// </summary>
    public string? ReferenciaExterna { get; set; }

    // --- Propiedades de navegación ---
    public Venta Venta { get; set; } = null!;
    public MetodoPago MetodoPago { get; set; } = null!;
    public TipoEstadoPago EstadoPago { get; set; } = null!;
}
