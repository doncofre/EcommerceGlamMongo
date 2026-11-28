using Glam.Services.DTOs.Productos;

namespace Glam.Services.Interfaces;

public interface IProductoService
{
    Task<IEnumerable<ProductoListadoDto>> GetTodosAsync();
    Task<ProductoDetalleDto?> GetByIdAsync(int id);
    Task<Dictionary<int, int>> GetCantidadesVendidasAsync();
    Task<IEnumerable<ProductoListadoDto>> BuscarAsync(string termino);
    Task<IEnumerable<ProductoListadoDto>> GetPorCategoriaAsync(int categoriaId);
    Task<ProductoDetalleDto> CrearAsync(CrearProductoDto dto, int usuarioId);
    Task<ProductoDetalleDto> ActualizarAsync(int id, ActualizarProductoDto dto, int usuarioId);
    Task EliminarAsync(int id, int usuarioId);
    Task AjustarStockAsync(int id, int cantidad, int usuarioId);
}
