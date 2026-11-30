namespace Glam.ExternalServices.MercadoPago;

/// <summary>
/// Interfaz para la integración con Mercado Pago.
///
/// Flujo de pago:
/// 1. El backend crea una "preferencia" con los ítems y montos.
/// 2. MP devuelve una URL donde el usuario completa el pago.
/// 3. MP llama a nuestro webhook con el resultado.
/// 4. Nuestro webhook actualiza el estado del pago en la base de datos.
/// </summary>
public interface IMercadoPagoService
{
    /// <summary>
    /// Crea una preferencia de pago en Mercado Pago.
    /// Devuelve la URL donde el usuario debe completar el pago.
    /// </summary>
    Task<PreferenciaPagoResult> CrearPreferenciaAsync(CrearPreferenciaRequest request);

    /// <summary>
    /// Procesa la notificación webhook de Mercado Pago.
    /// Se llama cuando MP nos notifica el resultado de un pago.
    /// </summary>
    Task<ResultadoPagoWebhook> ProcesarWebhookAsync(string paymentId);
}

public class CrearPreferenciaRequest
{
    public string Titulo { get; set; } = null!;
    public decimal Monto { get; set; }

    /// <summary>Nuestro Id de venta, para identificar el pago cuando llegue el webhook.</summary>
    public string ReferenciaExterna { get; set; } = null!;

    /// <summary>URL a la que MP redirige después de un pago exitoso.</summary>
    public string UrlExito { get; set; } = null!;

    /// <summary>URL a la que MP redirige después de un pago fallido.</summary>
    public string UrlFallo { get; set; } = null!;

    /// <summary>URL a la que MP redirige si el pago queda pendiente (ej: efectivo en Rapipago).</summary>
    public string UrlPendiente { get; set; } = null!;

    /// <summary>URL pública del webhook. MP la llama cada vez que cambia el estado del pago.</summary>
    public string? UrlNotificacion { get; set; }
}

public class PreferenciaPagoResult
{
    public string PreferenciaId { get; set; } = null!;

    /// <summary>URL de producción para redirigir al usuario.</summary>
    public string UrlPago { get; set; } = null!;

    /// <summary>URL de sandbox para testing.</summary>
    public string UrlPagoSandbox { get; set; } = null!;
}

public class ResultadoPagoWebhook
{
    public string PaymentId { get; set; } = null!;
    public string Estado { get; set; } = null!; // approved, rejected, pending
    public string ReferenciaExterna { get; set; } = null!;
    public decimal Monto { get; set; }
}
