using Microsoft.Extensions.Configuration;
using MercadoPago.Client.Preference;
using MercadoPago.Config;
using MercadoPago.Resource.Preference;
using MercadoPago.Client.Payment;
using MercadoPago.Http;
using MercadoPago.Client;

namespace Glam.ExternalServices.MercadoPago;

/// <summary>
/// Implementación de la integración con Mercado Pago (SDK 2.x).
/// El access token se pasa explícitamente en cada llamada via RequestOptions
/// para evitar problemas con la configuración estática global del SDK.
/// </summary>
public class MercadoPagoService : IMercadoPagoService
{
    private readonly string _accessToken;
    private readonly RequestOptions _requestOptions;

    public MercadoPagoService(IConfiguration configuration)
    {
        _accessToken = configuration["MercadoPago:AccessToken"]
            ?? throw new InvalidOperationException("MercadoPago:AccessToken no configurado en appsettings.");

        // Configuración global (fallback)
        MercadoPagoConfig.AccessToken = _accessToken;

        // RequestOptions por llamada — más confiable en el SDK 2.x
        _requestOptions = new RequestOptions
        {
            AccessToken = _accessToken
        };
    }

    public async Task<PreferenciaPagoResult> CrearPreferenciaAsync(CrearPreferenciaRequest request)
    {
        var client = new PreferenceClient();

        // MP solo acepta auto_return y notification_url con URLs HTTPS públicas (no localhost)
        var esPublica = request.UrlExito.StartsWith("https://", StringComparison.OrdinalIgnoreCase);

        var preference = await client.CreateAsync(
            new PreferenceRequest
            {
                Items =
                [
                    new PreferenceItemRequest
                    {
                        Title      = request.Titulo,
                        Quantity   = 1,
                        UnitPrice  = request.Monto,
                        CurrencyId = "ARS"
                    }
                ],
                ExternalReference = request.ReferenciaExterna,
                BackUrls = new PreferenceBackUrlsRequest
                {
                    Success = request.UrlExito,
                    Failure = request.UrlFallo,
                    Pending = request.UrlPendiente
                },
                // Volver solo a la tienda cuando el pago se aprueba
                AutoReturn = esPublica ? "approved" : null,
                // Webhook: MP avisa cada cambio de estado del pago
                NotificationUrl = esPublica ? request.UrlNotificacion : null,
                StatementDescriptor = "GLAM"
            },
            _requestOptions   // ← token explícito por llamada
        );

        return new PreferenciaPagoResult
        {
            PreferenciaId  = preference.Id,
            UrlPago        = preference.InitPoint,        // producción
            UrlPagoSandbox = preference.SandboxInitPoint  // sandbox/testing
        };
    }

    public async Task<ResultadoPagoWebhook> ProcesarWebhookAsync(string paymentId)
    {
        var client  = new PaymentClient();
        var payment = await client.GetAsync(long.Parse(paymentId), _requestOptions);

        var estado = payment.Status switch
        {
            "approved" => "approved",
            "rejected" => "rejected",
            _          => "pending"
        };

        return new ResultadoPagoWebhook
        {
            PaymentId         = paymentId,
            Estado            = estado,
            ReferenciaExterna = payment.ExternalReference ?? string.Empty,
            Monto             = payment.TransactionAmount ?? 0
        };
    }
}
