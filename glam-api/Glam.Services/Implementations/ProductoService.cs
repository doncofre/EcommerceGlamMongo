using Glam.Data.Entities;
using Glam.Data.Repositories.Interfaces;
using Glam.Services.DTOs.Productos;
using Glam.Services.Exceptions;
using Glam.Services.Interfaces;
using System.Text.Json;

namespace Glam.Services.Implementations;

public class ProductoService : IProductoService
{
    private readonly IUnitOfWork _unitOfWork;

    public ProductoService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<IEnumerable<ProductoListadoDto>> GetTodosAsync()
    {
        var productos = await _unitOfWork.Productos.GetAllConCategoriaAsync();
        return productos.Select(MapearListado);
    }

    public Task<Dictionary<int, int>> GetCantidadesVendidasAsync()
        => _unitOfWork.Productos.GetCantidadesVendidasAsync();

    public async Task<ProductoDetalleDto?> GetByIdAsync(int id)
    {
        var producto = await _unitOfWork.Productos.GetByIdConDetallesAsync(id);
        return producto == null ? null : MapearDetalle(producto);
    }

    public async Task<IEnumerable<ProductoListadoDto>> BuscarAsync(string termino)
    {
        var productos = await _unitOfWork.Productos.BuscarAsync(termino);
        return productos.Select(MapearListado);
    }

    public async Task<IEnumerable<ProductoListadoDto>> GetPorCategoriaAsync(int categoriaId)
    {
        var productos = await _unitOfWork.Productos.GetPorCategoriaAsync(categoriaId);
        return productos.Select(MapearListado);
    }

    public async Task<ProductoDetalleDto> CrearAsync(CrearProductoDto dto, int usuarioId)
    {
        var producto = new Producto
        {
            CategoriaId = dto.CategoriaId,
            ProveedorId = dto.ProveedorId,
            Nombre = dto.Nombre,
            Marca = dto.Marca,
            CodigoBarra = dto.CodigoBarra,
            Variante = string.IsNullOrWhiteSpace(dto.Variante) ? null : dto.Variante.Trim(),
            Descripcion = dto.Descripcion,
            ImagenUrl = dto.ImagenUrl,
            Costo = dto.Costo,
            PrecioVenta = dto.PrecioVenta,
            Descuento = dto.Descuento,
            Stock = dto.Stock,
            Activo = true,
            FechaCreacion = DateTime.UtcNow
        };

        await _unitOfWork.Productos.AddAsync(producto);

        await _unitOfWork.AuditLogs.RegistrarAsync(new AuditLog
        {
            UsuarioId = usuarioId,
            Accion = "CreoProducto",
            Entidad = "Producto",
            ValorNuevo = JsonSerializer.Serialize(dto),
            Fecha = DateTime.UtcNow
        });

        await _unitOfWork.SaveChangesAsync();

        var productoConDetalles = await _unitOfWork.Productos.GetByIdConDetallesAsync(producto.Id)
            ?? throw new BusinessException("Error al obtener el producto creado.");

        return MapearDetalle(productoConDetalles);
    }

    public async Task<ProductoDetalleDto> ActualizarAsync(int id, ActualizarProductoDto dto, int usuarioId)
    {
        var producto = await _unitOfWork.Productos.GetByIdConDetallesAsync(id)
            ?? throw new NotFoundException("Producto", id);

        var estadoAnterior = JsonSerializer.Serialize(MapearDetalle(producto));

        producto.CategoriaId = dto.CategoriaId;
        producto.ProveedorId = dto.ProveedorId;
        producto.Nombre = dto.Nombre;
        producto.Marca = dto.Marca;
        producto.CodigoBarra = dto.CodigoBarra;
        producto.Variante = string.IsNullOrWhiteSpace(dto.Variante) ? null : dto.Variante.Trim();
        producto.Descripcion = dto.Descripcion;
        producto.ImagenUrl = dto.ImagenUrl;
        producto.Costo = dto.Costo;
        producto.PrecioVenta = dto.PrecioVenta;
        producto.Descuento = dto.Descuento;
        producto.FechaModificacion = DateTime.UtcNow;

        _unitOfWork.Productos.Update(producto);

        await _unitOfWork.AuditLogs.RegistrarAsync(new AuditLog
        {
            UsuarioId = usuarioId,
            Accion = "ActualizoProducto",
            Entidad = "Producto",
            EntidadId = id,
            ValorAnterior = estadoAnterior,
            ValorNuevo = JsonSerializer.Serialize(dto),
            Fecha = DateTime.UtcNow
        });

        await _unitOfWork.SaveChangesAsync();

        // Recargar categoría/proveedor por si cambiaron (MongoDB no actualiza las navegaciones solo)
        return MapearDetalle(await _unitOfWork.Productos.GetByIdConDetallesAsync(id) ?? producto);
    }

    public async Task EliminarAsync(int id, int usuarioId)
    {
        var producto = await _unitOfWork.Productos.GetByIdAsync(id)
            ?? throw new NotFoundException("Producto", id);

        producto.Activo = false;
        producto.FechaModificacion = DateTime.UtcNow;
        _unitOfWork.Productos.Update(producto);

        await _unitOfWork.AuditLogs.RegistrarAsync(new AuditLog
        {
            UsuarioId = usuarioId,
            Accion = "DesactivoProducto",
            Entidad = "Producto",
            EntidadId = id,
            Fecha = DateTime.UtcNow
        });

        await _unitOfWork.SaveChangesAsync();
    }

    public async Task AjustarStockAsync(int id, int cantidad, int usuarioId)
    {
        var producto = await _unitOfWork.Productos.GetByIdAsync(id)
            ?? throw new NotFoundException("Producto", id);

        var stockAnterior = producto.Stock;
        producto.Stock = cantidad;
        producto.FechaModificacion = DateTime.UtcNow;
        _unitOfWork.Productos.Update(producto);

        await _unitOfWork.AuditLogs.RegistrarAsync(new AuditLog
        {
            UsuarioId = usuarioId,
            Accion = "AjusteStock",
            Entidad = "Producto",
            EntidadId = id,
            ValorAnterior = stockAnterior.ToString(),
            ValorNuevo = cantidad.ToString(),
            Fecha = DateTime.UtcNow
        });

        await _unitOfWork.SaveChangesAsync();
    }

    // Mapeos manuales
    private static ProductoListadoDto MapearListado(Producto p) => new()
    {
        Id = p.Id,
        CategoriaId = p.CategoriaId,
        CategoriaNombre = p.Categoria?.Nombre ?? string.Empty,
        Nombre = p.Nombre,
        Marca = p.Marca,
        CodigoBarra = p.CodigoBarra,
        Variante = p.Variante,
        Descripcion = p.Descripcion,
        ImagenUrl = p.ImagenUrl,
        Costo = p.Costo,
        PrecioVenta = p.PrecioVenta,
        Descuento = p.Descuento,
        Stock = p.Stock,
        Activo = p.Activo,
        FechaCreacion = p.FechaCreacion,
    };

    private static ProductoDetalleDto MapearDetalle(Producto p) => new()
    {
        Id = p.Id,
        CategoriaId = p.CategoriaId,
        Categoria = p.Categoria?.Nombre ?? string.Empty,
        ProveedorId = p.ProveedorId,
        Proveedor = p.Proveedor?.Nombre,
        Nombre = p.Nombre,
        Marca = p.Marca,
        CodigoBarra = p.CodigoBarra,
        Variante = p.Variante,
        Descripcion = p.Descripcion,
        ImagenUrl = p.ImagenUrl,
        Costo = p.Costo,
        PrecioVenta = p.PrecioVenta,
        Descuento = p.Descuento,
        Stock = p.Stock,
        Activo = p.Activo,
        FechaCreacion = p.FechaCreacion,
        FechaModificacion = p.FechaModificacion
    };
}
