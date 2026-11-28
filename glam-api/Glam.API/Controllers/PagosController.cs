using Glam.Data.Context;
using Glam.ExternalServices.MercadoPago;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Driver;

namespace Glam.API.Controllers;

[ApiController]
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

    /// <summary>
    /// Lista los métodos de pago habilitados para compras online (público).
    /// Los métodos deshabilitados por el admin no aparecen en el checkout.
    /// </summary>
    [HttpGet("metodos")]
    public async Task<IActionResult> GetMetodos()
    {
        var metodos = (await _context.MetodosPago.ToListAsync(
                m => m.HabilitadoOnline,
                q => q.SortBy(m => m.Id)))
            .Select(m => new { m.Id, m.Descripcion })
            .ToList();

        return Ok(metodos);
    }

    /// <summary>
    /// Lista TODOS los métodos de pago con su estado (solo admin).
    /// Incluye los deshabilitados para que el admin pueda gestionarlos.
    /// </summary>
    [HttpGet("metodos/admin")]
    [Authorize(Policy = "SoloAdmin")]
    public async Task<IActionResult> GetMetodosAdmin()
    {
        var metodos = (await _context.MetodosPago.ToListAsync(q => q.SortBy(m => m.Id)))
            .Select(m => new { m.Id, m.Descripcion, m.HabilitadoOnline })
            .ToList();

        return Ok(metodos);
    }

    /// <summary>
    /// Alterna el estado HabilitadoOnline de un método de pago (solo admin).
    /// Si estaba habilitado lo deshabilita, y viceversa.
    /// </summary>
    [HttpPatch("metodos/{id}/toggle")]
    [Authorize(Policy = "SoloAdmin")]
    public async Task<IActionResult> ToggleMetodo(int id)
    {
        var metodo = await _context.MetodosPago.FindAsync(id);
        if (metodo == null) return NotFound(new { mensaje = "Método de pago no encontrado." });

        metodo.HabilitadoOnline = !metodo.HabilitadoOnline;
        await _context.SaveChangesAsync();

        return Ok(new { metodo.Id, metodo.Descripcion, metodo.HabilitadoOnline });
    }

    /// <summary>
    /// Crea una preferencia de pago en MercadoPago y devuelve la URL de pago.
    /// En sandbox usa SandboxInitPoint; en producción usa InitPoint.
    /// </summary>
    [HttpPost("mercadopago/preferencia/{ventaId}")]
    [Authorize]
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

    /// <summary>
    /// Webhook de MercadoPago: MP notifica el resultado del pago.
    /// Se configura en el panel de MP Developer.
    /// </summary>
    [HttpPost("mercadopago/webhook")]
    [AllowAnonymous]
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
