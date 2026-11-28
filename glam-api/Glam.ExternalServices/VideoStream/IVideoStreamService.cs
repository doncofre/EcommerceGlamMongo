namespace Glam.ExternalServices.VideoStream;

/// <summary>
/// Interfaz para el servicio de videos externos (Vimeo o Cloudflare Stream).
/// Los videos no se almacenan en nuestro servidor para ahorrar costos y ancho de banda.
/// </summary>
public interface IVideoStreamService
{
    /// <summary>
    /// Genera una URL segura y temporal para reproducir un video.
    /// La URL expira después de un tiempo para evitar que se comparta.
    /// </summary>
    Task<string> GenerarUrlSeguraAsync(string videoUrl, int minutosValidez = 60);

    /// <summary>
    /// Verifica que una URL de video sea válida y accesible.
    /// Se llama al crear o actualizar un video para validar la URL antes de guardarla.
    /// </summary>
    Task<bool> ValidarVideoUrlAsync(string videoUrl);
}
