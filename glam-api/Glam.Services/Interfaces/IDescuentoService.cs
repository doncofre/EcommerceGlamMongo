using Glam.Services.DTOs.Descuentos;

namespace Glam.Services.Interfaces;

public interface IDescuentoService
{
    /// <summary>
    /// Calcula el descuento final que aplica a una venta.
    /// Regla: toma el mayor descuento disponible (global, por categoría, por tipo de cliente)
    /// y le suma el cupón si se proporcionó uno válido.
    /// </summary>
    Task<ResultadoDescuentoDto> CalcularDescuentoAsync(CalcularDescuentoDto request);

    Task<IEnumerable<DescuentoDto>> GetTodosAsync();
    Task<DescuentoDto> CrearAsync(CrearDescuentoDto dto);
    Task<DescuentoDto> ActualizarAsync(int id, CrearDescuentoDto dto);
    Task EliminarAsync(int id);

    // Cupones
    Task<CuponDto?> ValidarCuponAsync(string codigo);
    Task<IEnumerable<CuponDto>> GetTodosCuponesAsync();
    Task<CuponDto> CrearCuponAsync(CrearCuponDto dto);
    Task EliminarCuponAsync(int id);
}
