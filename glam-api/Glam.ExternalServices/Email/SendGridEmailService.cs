using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SendGrid;
using SendGrid.Helpers.Mail;

namespace Glam.ExternalServices.Email;

/// <summary>
/// Implementación del servicio de email usando SendGrid.
/// Para activarlo se necesita una API Key de SendGrid en appsettings.
/// Docs: https://docs.sendgrid.com/for-developers/sending-email/quickstart-csharp
/// </summary>
public class SendGridEmailService : IEmailService
{
    private readonly string _apiKey;
    private readonly string _fromEmail;
    private readonly string _fromName;
    private readonly ILogger<SendGridEmailService> _logger;

    public SendGridEmailService(IConfiguration config, ILogger<SendGridEmailService> logger)
    {
        _apiKey    = config["SendGrid:ApiKey"]   ?? throw new InvalidOperationException("SendGrid:ApiKey no está configurado.");
        _fromEmail = config["SendGrid:FromEmail"] ?? "noreply@glamrosario.com";
        _fromName  = config["SendGrid:FromName"]  ?? "GLAM Rosario";
        _logger    = logger;
    }

    public async Task EnviarConfirmacionCuentaAsync(string emailDestino, string nombreUsuario, string urlConfirmacion)
    {
        var asunto = "Confirmá tu cuenta en GLAM Rosario 💅";
        var html = PlantillaConfirmacion(nombreUsuario, urlConfirmacion);
        await EnviarAsync(emailDestino, nombreUsuario, asunto, html);
    }

    public async Task EnviarResetPasswordAsync(string emailDestino, string nombreUsuario, string urlReset)
    {
        var asunto = "Restablecé tu contraseña — GLAM Rosario";
        var html = PlantillaResetPassword(nombreUsuario, urlReset);
        await EnviarAsync(emailDestino, nombreUsuario, asunto, html);
    }

    // ─── Método privado de envío ─────────────────────────────

    private async Task EnviarAsync(string emailDestino, string nombreDestino, string asunto, string html)
    {
        try
        {
            var client  = new SendGridClient(_apiKey);
            var from    = new EmailAddress(_fromEmail, _fromName);
            var to      = new EmailAddress(emailDestino, nombreDestino);
            var mensaje = MailHelper.CreateSingleEmail(from, to, asunto, plainTextContent: null, html);

            var response = await client.SendEmailAsync(mensaje);

            if (!response.IsSuccessStatusCode)
            {
                var body = await response.Body.ReadAsStringAsync();
                _logger.LogError("SendGrid error {StatusCode}: {Body}", response.StatusCode, body);
                throw new Exception($"Error al enviar email: {response.StatusCode}");
            }

            _logger.LogInformation("Email enviado a {Email}: {Asunto}", emailDestino, asunto);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al enviar email a {Email}", emailDestino);
            throw;
        }
    }

    // ─── Plantillas HTML ──────────────────────────────────────

    private static string PlantillaConfirmacion(string nombre, string url) => $"""
        <!DOCTYPE html>
        <html lang="es">
        <head><meta charset="UTF-8"><meta name="viewport" content="width=device-width, initial-scale=1.0"></head>
        <body style="margin:0;padding:0;background:#f9f9f9;font-family:Arial,sans-serif;">
          <table width="100%" cellpadding="0" cellspacing="0" style="background:#f9f9f9;padding:40px 0;">
            <tr><td align="center">
              <table width="580" cellpadding="0" cellspacing="0" style="background:#ffffff;border-radius:12px;overflow:hidden;box-shadow:0 2px 8px rgba(0,0,0,0.08);">
                <!-- Header -->
                <tr><td style="background:linear-gradient(135deg,#e91e8c,#f06292);padding:32px 40px;text-align:center;">
                  <h1 style="margin:0;color:#ffffff;font-size:28px;letter-spacing:1px;">💅 GLAM Rosario</h1>
                </td></tr>
                <!-- Body -->
                <tr><td style="padding:40px;">
                  <h2 style="color:#333333;margin-top:0;">¡Hola, {nombre}!</h2>
                  <p style="color:#555555;line-height:1.6;">
                    Gracias por registrarte en <strong>GLAM Rosario</strong>. Para activar tu cuenta y empezar a comprar,
                    confirmá tu dirección de email haciendo click en el botón de abajo.
                  </p>
                  <div style="text-align:center;margin:32px 0;">
                    <a href="{url}" style="background:#e91e8c;color:#ffffff;text-decoration:none;padding:14px 32px;border-radius:8px;font-size:16px;font-weight:bold;display:inline-block;">
                      Confirmar mi cuenta
                    </a>
                  </div>
                  <p style="color:#888888;font-size:13px;">
                    Este link es válido por <strong>24 horas</strong>. Si no creaste esta cuenta, podés ignorar este email.
                  </p>
                  <p style="color:#aaaaaa;font-size:12px;word-break:break-all;">
                    O copiá este link en tu navegador:<br>{url}
                  </p>
                </td></tr>
                <!-- Footer -->
                <tr><td style="background:#f9f9f9;padding:20px 40px;text-align:center;border-top:1px solid #eeeeee;">
                  <p style="color:#aaaaaa;font-size:12px;margin:0;">© {DateTime.UtcNow.Year} GLAM Rosario · glamrosario.oficial@gmail.com</p>
                </td></tr>
              </table>
            </td></tr>
          </table>
        </body>
        </html>
        """;

    private static string PlantillaResetPassword(string nombre, string url) => $"""
        <!DOCTYPE html>
        <html lang="es">
        <head><meta charset="UTF-8"><meta name="viewport" content="width=device-width, initial-scale=1.0"></head>
        <body style="margin:0;padding:0;background:#f9f9f9;font-family:Arial,sans-serif;">
          <table width="100%" cellpadding="0" cellspacing="0" style="background:#f9f9f9;padding:40px 0;">
            <tr><td align="center">
              <table width="580" cellpadding="0" cellspacing="0" style="background:#ffffff;border-radius:12px;overflow:hidden;box-shadow:0 2px 8px rgba(0,0,0,0.08);">
                <!-- Header -->
                <tr><td style="background:linear-gradient(135deg,#e91e8c,#f06292);padding:32px 40px;text-align:center;">
                  <h1 style="margin:0;color:#ffffff;font-size:28px;letter-spacing:1px;">💅 GLAM Rosario</h1>
                </td></tr>
                <!-- Body -->
                <tr><td style="padding:40px;">
                  <h2 style="color:#333333;margin-top:0;">Hola, {nombre}</h2>
                  <p style="color:#555555;line-height:1.6;">
                    Recibimos una solicitud para restablecer la contraseña de tu cuenta en <strong>GLAM Rosario</strong>.
                    Hacé click en el botón de abajo para elegir una nueva contraseña.
                  </p>
                  <div style="text-align:center;margin:32px 0;">
                    <a href="{url}" style="background:#e91e8c;color:#ffffff;text-decoration:none;padding:14px 32px;border-radius:8px;font-size:16px;font-weight:bold;display:inline-block;">
                      Restablecer contraseña
                    </a>
                  </div>
                  <p style="color:#888888;font-size:13px;">
                    Este link es válido por <strong>1 hora</strong>. Si no solicitaste el cambio, ignorá este email — tu contraseña no será modificada.
                  </p>
                  <p style="color:#aaaaaa;font-size:12px;word-break:break-all;">
                    O copiá este link en tu navegador:<br>{url}
                  </p>
                </td></tr>
                <!-- Footer -->
                <tr><td style="background:#f9f9f9;padding:20px 40px;text-align:center;border-top:1px solid #eeeeee;">
                  <p style="color:#aaaaaa;font-size:12px;margin:0;">© {DateTime.UtcNow.Year} GLAM Rosario · glamrosario.oficial@gmail.com</p>
                </td></tr>
              </table>
            </td></tr>
          </table>
        </body>
        </html>
        """;
}
