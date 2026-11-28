using Microsoft.Extensions.Configuration;

namespace Glam.ExternalServices.VideoStream;

/// <summary>
/// Implementación del servicio de video.
/// Por ahora devuelve la URL directamente (para Vimeo con privacidad por dominio).
/// Si se migra a Cloudflare Stream, se puede implementar la generación de URLs firmadas aquí.
/// </summary>
public class VideoStreamService : IVideoStreamService
{
    private readonly IConfiguration _configuration;

    public VideoStreamService(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public Task<string> GenerarUrlSeguraAsync(string videoUrl, int minutosValidez = 60)
    {
        // TODO: Si se usa Cloudflare Stream, implementar URLs firmadas con tiempo de expiración.
        // Por ahora, con Vimeo y privacidad por dominio, la URL del video es suficiente.
        return Task.FromResult(videoUrl);
    }

    public async Task<bool> ValidarVideoUrlAsync(string videoUrl)
    {
        // Validación básica: verificar que la URL sea accesible
        try
        {
            using var httpClient = new HttpClient();
            httpClient.Timeout = TimeSpan.FromSeconds(10);
            var response = await httpClient.SendAsync(
                new HttpRequestMessage(HttpMethod.Head, videoUrl));
            return response.IsSuccessStatusCode;
        }
        catch
        {
            return false;
        }
    }
}
