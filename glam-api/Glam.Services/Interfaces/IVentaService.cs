using Glam.Services.DTOs.Ventas;

namespace Glam.Services.Interfaces;

public interface IVentaService
{
    Task<VentaDetalleDto?> GetByIdAsync(int id);
    Task<IEnumerable<VentaListadoDto>> GetPorUsuarioAsync(int usuarioId);
    Task<IEnumerable<VentaListadoDto>> GetPorPeriodoAsync(DateTime desde, DateTime hasta);
    Task<IEnumerable<VentaListadoDto>> GetUltimasAsync(int cantidad);

    /// <summary>
    /// Crea una nueva venta aplicando la lógica de descuentos:
    /// 1. Obtiene todos los descuentos vigentes aplicables.
    /// 2. Toma el mayor descuento disponible.
    /// 3. Suma el cupón si se proporcionó uno.
    /// 4. Actualiza el stock de cada producto vendido.
    /// </summary>
    Task<VentaDetalleDto> CrearAsync(CrearVentaDto dto, int? usuarioId);

    Task<VentaDetalleDto> CambiarEstadoAsync(int id, int nuevoEstadoId, int usuarioId);

    /// <summary>Cambia el estado del envío de una venta y opcionalmente actualiza datos de seguimiento.</summary>
    Task<VentaDetalleDto> ActualizarEstadoEnvioAsync(int ventaId, ActualizarEstadoEnvioDto dto);
}
