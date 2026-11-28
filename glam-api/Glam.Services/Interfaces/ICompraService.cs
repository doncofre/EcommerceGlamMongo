using Glam.Services.DTOs.Compras;

namespace Glam.Services.Interfaces;

public interface ICompraService
{
    Task<CompraDetalleDto?> GetByIdAsync(int id);
    Task<IEnumerable<CompraListadoDto>> GetPorPeriodoAsync(DateTime desde, DateTime hasta);

    /// <summary>Crea una compra cargada manualmente desde la interfaz.</summary>
    Task<CompraDetalleDto> CrearManualAsync(CrearCompraDto dto, int usuarioId);

    /// <summary>
    /// Procesa un CSV de compra:
    /// - Los productos que coincidan se actualizan (precio y stock).
    /// - Los que no coincidan se crean como nuevos productos.
    /// Devuelve un resumen del resultado antes de confirmar.
    /// </summary>
    Task<ResultadoImportacionDto> ProcesarCsvAsync(Stream csvStream, int usuarioId);

    /// <summary>Confirma la importación del CSV y aplica los cambios.</summary>
    Task<CompraDetalleDto> ConfirmarImportacionAsync(ConfirmarImportacionDto dto, int usuarioId);
}
