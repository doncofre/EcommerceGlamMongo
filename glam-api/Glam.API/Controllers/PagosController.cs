using Glam.Data.Context;
using Glam.ExternalServices.MercadoPago;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Driver;
using Glam.API.Swagger;

namespace Glam.API.Controllers;

/// <summary>
/// Métodos de pago y pagos online con Mercado Pago.
/// </summary>
[ApiController]
[Produces("application/json")]
[Route("api/[controller]")]
public class PagosController : ControllerBase
{
    private readonly GlamDbContext _context;
    private readonly IMercadoPagoService _mpService;
    private readonly ILogger<PagosController> _logger;

    public PagosController(GlamDbContext context, IMercadoPagoService mpService, ILogger<PagosController> logger)
    {
        _context = context;
        _mpService = mpService;
        _logger = logger;
    }

    /// <summary>Lista los métodos de pago habilitados para comprar online (público).</summary>
    /// <response code="200">Métodos habilitados.</response>
    [HttpGet("metodos")]
    [ProducesResponseType(typeof(IEnumerable<MetodoPagoResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMetodos()
    {
        var metodos = (await _context.MetodosPago.ToListAsync(
                m => m.HabilitadoOnline,
                q => q.SortBy(m => m.Id)))
            .Select(m => new { m.Id, m.Descripcion })
            .ToList();

        return Ok(metodos);
    }

    /// <summary>Lista todos los métodos de pago con su estado (solo admin).</summary>
    /// <response code="200">Métodos de pago.</response>
    [HttpGet("metodos/admin")]
    [Authorize(Policy = "SoloAdmin")]
    [ProducesResponseType(typeof(IEnumerable<MetodoPagoAdminResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMetodosAdmin()
    {
        var metodos = (await _context.MetodosPago.ToListAsync(q => q.SortBy(m => m.Id)))
            .Select(m => new { m.Id, m.Descripcion, m.HabilitadoOnline })
            .ToList();

        return Ok(metodos);
    }

    /// <summary>Habilita o deshabilita un método de pago para el checkout online (solo admin).</summary>
    /// <param name="id">Id del método de pago.</param>
    /// <response code="200">Método actualizado.</response>
    /// <response code="404">No existe el método de pago.</response>
    [HttpPatch("metodos/{id}/toggle")]
    [Authorize(Policy = "SoloAdmin")]
    [ProducesResponseType(typeof(MetodoPagoAdminResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ToggleMetodo(int id)
    {
        var metodo = await _context.MetodosPago.FindAsync(id);
        if (metodo == null) return NotFound(new { mensaje = "Método de pago no encontrado." });

        metodo.HabilitadoOnline = !metodo.HabilitadoOnline;
        await _context.SaveChangesAsync();

        return Ok(new { metodo.Id, metodo.Descripcion, metodo.HabilitadoOnline });
    }

    /// <summary>Crea una preferencia de pago en Mercado Pago para una venta.</summary>
    /// <remarks>
    /// Devuelve la URL a la que hay que redirigir al cliente para pagar. Al terminar, Mercado Pago
    /// lo devuelve a `/pago/exito`, `/pago/error` o `/pago/pendiente` y avisa el resultado al webhook.
    /// Un cliente solo puede pagar sus propias ventas.
    /// </remarks>
    /// <param name="ventaId">Id de la venta a pagar.</param>
    /// <param name="config">Configuración interna (no es un parámetro de la request).</param>
    /// <response code="200">Preferencia creada.</response>
    /// <response code="400">La venta no está pendiente de pago.</response>
    /// <response code="403">La venta es de otro usuario.</response>
    /// <response code="404">No existe la venta.</response>
    /// <response code="500">Error de comunicación con Mercado Pago.</response>
    [HttpPost("mercadopago/preferencia/{ventaId}")]
    [Authorize]
    [ProducesResponseType(typeof(PreferenciaMercadoPagoResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> CrearPreferenciaMercadoPago(int ventaId, [FromServices] IConfiguration config)
    {
        var venta = await _context.Ventas.FindAsync(ventaId);
        if (venta == null) return NotFound(new { exito = false, mensaje = "Venta no encontrada." });
        if (!PuedeVerVenta(venta.UsuarioId)) return Forbid();
        if (venta.EstadoVentaId != 1)
            return BadRequest(new { exito = false, mensaje = "La venta no está pendiente de pago." });

        var baseUrl = (config["FrontendUrl"] ?? "http://localhost:3000").TrimEnd('/');
        var esSandbox = config["MercadoPago:Sandbox"] == "true";

        try
        {
            var resultado = await _mpService.CrearPreferenciaAsync(new CrearPreferenciaRequest
            {
                Titulo = $"Compra GLAM #{ventaId}",
                Monto = venta.Total,
                ReferenciaExterna = ventaId.ToString(),
                UrlExito = $"{baseUrl}/pago/exito?ventaId={ventaId}",
                UrlFallo = $"{baseUrl}/pago/error?ventaId={ventaId}",
                UrlPendiente = $"{baseUrl}/pago/pendiente?ventaId={ventaId}",
                UrlNotificacion = $"{baseUrl}/api/pagos/mercadopago/webhook"
            });

            // En sandbox usar la URL de prueba, en producción la URL real
            var urlPago = esSandbox ? resultado.UrlPagoSandbox : resultado.UrlPago;
            return Ok(new { urlPago, preferenciaId = resultado.PreferenciaId });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al crear la preferencia de Mercado Pago para la venta {VentaId}", ventaId);
            return StatusCode(500, new { exito = false, mensaje = "No se pudo iniciar el pago con Mercado Pago. Intentá de nuevo." });
        }
    }

    /// <summary>Confirma el resultado de un pago al volver de Mercado Pago.</summary>
    /// <remarks>
    /// La página `/pago/exito` (o error / pendiente) lo llama con el `payment_id` que agrega Mercado Pago
    /// a la URL. Consulta el pago en Mercado Pago (no confía en la URL) y actualiza el pago y la venta.
    /// Así el estado queda bien aunque el webhook todavía no haya llegado.
    /// </remarks>
    /// <param name="paymentId">Id del pago en Mercado Pago (parámetro payment_id de la URL de retorno).</param>
    /// <response code="200">Estado del pago: approved, pending o rejected.</response>
    /// <response code="403">El pago corresponde a una venta de otro usuario.</response>
    /// <response code="404">No se encontró el pago o la venta.</response>
    [HttpPost("mercadopago/confirmar/{paymentId}")]
    [Authorize]
    [ProducesResponseType(typeof(ResultadoPagoResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ConfirmarPago(string paymentId)
    {
        ResultadoPagoWebhook resultado;
        try
        {
            resultado = await _mpService.ProcesarWebhookAsync(paymentId);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "No se pudo consultar el pago {PaymentId} en Mercado Pago", paymentId);
            return NotFound(new { exito = false, mensaje = "No se encontró el pago en Mercado Pago." });
        }

        if (!int.TryParse(resultado.ReferenciaExterna, out var ventaId))
            return NotFound(new { exito = false, mensaje = "El pago no corresponde a una venta de la tienda." });

        var venta = await _context.Ventas.FindAsync(ventaId);
        if (venta == null) return NotFound(new { exito = false, mensaje = "Venta no encontrada." });
        if (!PuedeVerVenta(venta.UsuarioId)) return Forbid();

        await RegistrarResultadoAsync(resultado, ventaId);
        return Ok(new { ventaId, estado = resultado.Estado });
    }

    /// <summary>Webhook que llama Mercado Pago al cambiar el estado de un pago.</summary>
    /// <remarks>
    /// Uso interno de Mercado Pago. Acepta los dos formatos de notificación:
    /// IPN (`?topic=payment&amp;id=123`) y Webhooks (`?type=payment&amp;data.id=123` o el mismo dato en el body).
    /// El estado real se consulta a Mercado Pago con el Id recibido, así que una notificación falsa no cambia nada.
    /// Siempre responde 200 (si falla, Mercado Pago reintenta).
    /// </remarks>
    /// <response code="200">Notificación recibida.</response>
    [HttpPost("mercadopago/webhook")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> Webhook()
    {
        var (tipo, id) = await LeerNotificacionAsync();
        if (tipo != "payment" || string.IsNullOrEmpty(id)) return Ok(); // solo interesan los pagos

        try
        {
            var resultado = await _mpService.ProcesarWebhookAsync(id);
            if (int.TryParse(resultado.ReferenciaExterna, out var ventaId))
                await RegistrarResultadoAsync(resultado, ventaId);
        }
        catch (Exception ex)
        {
            // Se loguea y se responde 200 igual: MP reintenta las notificaciones fallidas
            _logger.LogWarning(ex, "Error procesando el webhook de Mercado Pago (pago {PaymentId})", id);
        }

        return Ok();
    }

    // --- Helpers ---

    /// <summary>Admin ve todas las ventas; un cliente solo las propias.</summary>
    private bool PuedeVerVenta(int? usuarioIdVenta)
    {
        if (User.IsInRole(Glam.Data.Entities.Roles.Admin)) return true;
        var claim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier);
        return claim != null && int.TryParse(claim.Value, out var id) && usuarioIdVenta == id;
    }

    /// <summary>Guarda el resultado del pago en el Pago y en la Venta (idempotente).</summary>
    private async Task RegistrarResultadoAsync(ResultadoPagoWebhook resultado, int ventaId)
    {
        var pago = await _context.Pagos.FirstOrDefaultAsync(p => p.VentaId == ventaId);
        if (pago != null)
        {
            pago.TransaccionExternaId = resultado.PaymentId;
            pago.EstadoPagoId = resultado.Estado switch
            {
                "approved" => 2, // Aprobado
                "rejected" => 3, // Rechazado
                _ => 1           // Pendiente
            };
            if (resultado.Estado == "approved") pago.FechaPago = DateTime.UtcNow;
            _context.Pagos.Update(pago);
        }

        // Pago aprobado → venta completada (solo si seguía pendiente)
        var venta = await _context.Ventas.FindAsync(ventaId);
        if (venta != null && resultado.Estado == "approved" && venta.EstadoVentaId == 1)
        {
            venta.EstadoVentaId = 2;
            _context.Ventas.Update(venta);
        }

        await _context.SaveChangesAsync();
    }

    /// <summary>Lee tipo e Id del pago de la query (IPN o Webhooks) o del body JSON.</summary>
    private async Task<(string? Tipo, string? Id)> LeerNotificacionAsync()
    {
        var q = Request.Query;
        var tipo = q["topic"].FirstOrDefault() ?? q["type"].FirstOrDefault();
        var id = q["data.id"].FirstOrDefault() ?? q["id"].FirstOrDefault();

        if ((tipo == null || id == null) && Request.ContentLength > 0)
        {
            try
            {
                using var json = await System.Text.Json.JsonDocument.ParseAsync(Request.Body);
                var raiz = json.RootElement;
                if (tipo == null && raiz.TryGetProperty("type", out var t)) tipo = t.GetString();
                if (raiz.TryGetProperty("data", out var data) && data.TryGetProperty("id", out var did))
                    id = did.ValueKind == System.Text.Json.JsonValueKind.Number ? did.GetRawText() : did.GetString();
            }
            catch (System.Text.Json.JsonException) { /* body vacío o inválido: se ignora */ }
        }

        return (tipo, id);
    }
}
