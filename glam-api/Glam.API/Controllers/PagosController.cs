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

    public PagosController(GlamDbContext context, IMercadoPagoService mpService)
    {
        _context = context;
        _mpService = mpService;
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
    /// Devuelve la URL a la que hay que redirigir al cliente para pagar.
    /// </remarks>
    /// <param name="ventaId">Id de la venta a pagar.</param>
    /// <param name="config">Configuración interna (no es un parámetro de la request).</param>
    /// <response code="200">Preferencia creada.</response>
    /// <response code="404">No existe la venta.</response>
    /// <response code="500">Error de comunicación con Mercado Pago.</response>
    [HttpPost("mercadopago/preferencia/{ventaId}")]
    [Authorize]
    [ProducesResponseType(typeof(PreferenciaMercadoPagoResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> CrearPreferenciaMercadoPago(int ventaId, [FromServices] IConfiguration config)
    {
        // Los detalles vienen embebidos en la venta
        var venta = await _context.Ventas.FindAsync(ventaId);

        if (venta == null) return NotFound(new { mensaje = "Venta no encontrada." });

        var baseUrl = config["FrontendUrl"] ?? "http://localhost:3000";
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
                UrlPendiente = $"{baseUrl}/pago/pendiente?ventaId={ventaId}"
            });

            // En sandbox usar la URL de prueba, en producción la URL real
            var urlPago = esSandbox ? resultado.UrlPagoSandbox : resultado.UrlPago;
            return Ok(new { urlPago, preferenciaId = resultado.PreferenciaId });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { mensaje = "Error al crear preferencia en MercadoPago.", detalle = ex.Message });
        }
    }

    /// <summary>Webhook que llama Mercado Pago al cambiar el estado de un pago.</summary>
    /// <remarks>
    /// Uso interno de Mercado Pago. Siempre responde 200 (si falla, Mercado Pago reintenta).
    /// </remarks>
    /// <param name="topic">Tipo de notificación (se procesa solo "payment").</param>
    /// <param name="id">Id del pago en Mercado Pago.</param>
    /// <response code="200">Notificación recibida.</response>
    [HttpPost("mercadopago/webhook")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> Webhook(
        [FromQuery] string topic,
        [FromQuery] string id)
    {
        // MP notifica con topic=payment, id=paymentId
        if (topic != "payment" || string.IsNullOrEmpty(id))
            return Ok(); // Ignorar notificaciones que no sean de pago

        try
        {
            var resultado = await _mpService.ProcesarWebhookAsync(id);

            // Buscar la venta por referencia externa
            if (int.TryParse(resultado.ReferenciaExterna, out var ventaId))
            {
                var pago = await _context.Pagos.FirstOrDefaultAsync(p => p.VentaId == ventaId);
                if (pago != null)
                {
                    pago.TransaccionExternaId = resultado.PaymentId;
                    pago.EstadoPagoId = resultado.Estado == "approved" ? 2 : // Aprobado
                                        resultado.Estado == "rejected" ? 3 : 1; // Rechazado / Pendiente

                    // Actualizar estado de la venta
                    var venta = await _context.Ventas.FindAsync(ventaId);
                    if (venta != null)
                        venta.EstadoVentaId = resultado.Estado == "approved" ? 2 : venta.EstadoVentaId;

                    await _context.SaveChangesAsync();
                }
            }
        }
        catch { /* Silenciar: MP reintenta si hay error */ }

        return Ok(); // Siempre 200 para MP
    }
}
