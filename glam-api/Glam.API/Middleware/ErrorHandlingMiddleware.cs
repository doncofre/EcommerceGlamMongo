using System.Net;
using System.Text.Json;
using Glam.Services.Exceptions;

namespace Glam.API.Middleware;

/// <summary>
/// Middleware global de manejo de errores.
/// Captura TODAS las excepciones no controladas de la aplicación y devuelve
/// siempre la misma estructura de respuesta JSON, sin exponer detalles internos.
///
/// Esto evita que cada controlador tenga que manejar sus propios try/catch.
/// </summary>
public class ErrorHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ErrorHandlingMiddleware> _logger;

    public ErrorHandlingMiddleware(RequestDelegate next, ILogger<ErrorHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            // Continuar con el pipeline normal
            await _next(context);
        }
        catch (Exception ex)
        {
            await ManejarExcepcionAsync(context, ex);
        }
    }

    private async Task ManejarExcepcionAsync(HttpContext context, Exception ex)
    {
        // Determinar el código HTTP y el mensaje según el tipo de excepción
        var (statusCode, mensaje) = ex switch
        {
            NotFoundException notFound =>
                (HttpStatusCode.NotFound, notFound.Message),

            BusinessException business =>
                (HttpStatusCode.BadRequest, business.Message),

            UnauthorizedException unauthorized =>
                (HttpStatusCode.Unauthorized, unauthorized.Message),

            ForbiddenException forbidden =>
                (HttpStatusCode.Forbidden, forbidden.Message),

            // Para cualquier otra excepción no esperada:
            // - Logueamos el detalle completo (para el desarrollador)
            // - Devolvemos un mensaje genérico (para el cliente)
            _ => (HttpStatusCode.InternalServerError, "Ocurrió un error interno. Por favor, intente nuevamente.")
        };

        // Loguear siempre. Para errores internos, incluimos la excepción completa.
        if (statusCode == HttpStatusCode.InternalServerError)
            _logger.LogError(ex, "Error interno no controlado: {Message}", ex.Message);
        else
            _logger.LogWarning("Error de negocio [{StatusCode}]: {Message}", (int)statusCode, ex.Message);

        // Construir respuesta JSON estandarizada
        var respuesta = new
        {
            exito = false,
            mensaje,
            // En desarrollo, incluir el stack trace para facilitar el debug
            detalle = context.Request.Host.Host == "localhost" ? ex.StackTrace : null
        };

        context.Response.ContentType = "application/json";
        context.Response.StatusCode = (int)statusCode;

        await context.Response.WriteAsync(
            JsonSerializer.Serialize(respuesta, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            }));
    }
}
