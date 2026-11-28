using Glam.Data.Entities;
using Glam.Data.Repositories.Interfaces;
using Glam.Services.DTOs.Compras;
using Glam.Services.Exceptions;
using Glam.Services.Interfaces;

namespace Glam.Services.Implementations;

public class CompraService : ICompraService
{
    private readonly IUnitOfWork _unitOfWork;

    public CompraService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<CompraDetalleDto?> GetByIdAsync(int id)
    {
        var compra = await _unitOfWork.Compras.GetByIdConDetallesAsync(id);
        return compra == null ? null : MapearDetalle(compra);
    }

    public async Task<IEnumerable<CompraListadoDto>> GetPorPeriodoAsync(DateTime desde, DateTime hasta)
    {
        var compras = await _unitOfWork.Compras.GetPorPeriodoAsync(desde, hasta);
        return compras.Select(MapearListado);
    }

    public async Task<CompraDetalleDto> CrearManualAsync(CrearCompraDto dto, int usuarioId)
    {
        var detalles = new List<DetalleCompra>();
        decimal total = 0;

        if (dto.ProveedorId.HasValue)
        {
            var proveedor = await _unitOfWork.Proveedores.GetByIdAsync(dto.ProveedorId.Value)
                ?? throw new NotFoundException($"Proveedor con Id {dto.ProveedorId} no encontrado.");
            if (!proveedor.Activo)
                throw new BusinessException($"El proveedor '{proveedor.Nombre}' está inactivo.");
        }

        foreach (var item in dto.Detalles)
        {
            var producto = await _unitOfWork.Productos.GetByIdAsync(item.ProductoId)
                ?? throw new NotFoundException($"Producto con Id {item.ProductoId} no encontrado.");

            var subtotal = item.PrecioUnitario * item.Cantidad;
            total += subtotal;

            // Actualizar stock y costo del producto
            producto.Stock += item.Cantidad;
            producto.Costo = item.PrecioUnitario;
            // El producto queda asociado al último proveedor al que se le compró
            if (dto.ProveedorId.HasValue)
                producto.ProveedorId = dto.ProveedorId.Value;
            producto.FechaModificacion = DateTime.UtcNow;
            _unitOfWork.Productos.Update(producto);

            detalles.Add(new DetalleCompra
            {
                ProductoId = item.ProductoId,
                Cantidad = item.Cantidad,
                PrecioUnitario = item.PrecioUnitario,
                Subtotal = subtotal
            });
        }

        var compra = new Compra
        {
            ProveedorId = dto.ProveedorId,
            FechaCompra = dto.FechaCompra,
            Total = total,
            OrigenCarga = "Manual",
            UsuarioRegistroId = usuarioId,
            Observaciones = dto.Observaciones,
            Detalles = detalles
        };

        await _unitOfWork.Compras.AddAsync(compra);
        await _unitOfWork.SaveChangesAsync();

        return (await GetByIdAsync(compra.Id))!;
    }

    // Stubs pendientes de implementación — sin async porque no tienen await
    public Task<ResultadoImportacionDto> ProcesarCsvAsync(Stream csvStream, int usuarioId)
    {
        // TODO: Implementar lectura y parsing del CSV
        // Formato esperado: CodigoBarra/Nombre, Cantidad, PrecioUnitario
        throw new NotImplementedException("Importación CSV pendiente de implementación.");
    }

    public Task<CompraDetalleDto> ConfirmarImportacionAsync(ConfirmarImportacionDto dto, int usuarioId)
    {
        // TODO: Implementar confirmación de importación
        throw new NotImplementedException("Confirmación de importación pendiente de implementación.");
    }

    private static CompraListadoDto MapearListado(Compra c) => new()
    {
        Id = c.Id,
        ProveedorNombre = c.Proveedor?.Nombre,
        FechaCompra = c.FechaCompra,
        Total = c.Total ?? 0,               // decimal? → decimal
        CantidadProductos = c.Detalles?.Count ?? 0,
        OrigenCarga = c.OrigenCarga,
        UsuarioRegistro = c.UsuarioRegistro != null
            ? $"{c.UsuarioRegistro.Nombre} {c.UsuarioRegistro.Apellido}"
            : string.Empty
    };

    private static CompraDetalleDto MapearDetalle(Compra c) => new()
    {
        Id = c.Id,
        ProveedorNombre = c.Proveedor?.Nombre, // era "Proveedor", ahora renombrado en el DTO
        FechaCompra = c.FechaCompra,
        Total = c.Total ?? 0,               // decimal? → decimal
        CantidadProductos = c.Detalles?.Count ?? 0,
        OrigenCarga = c.OrigenCarga,
        UsuarioRegistro = c.UsuarioRegistro != null
            ? $"{c.UsuarioRegistro.Nombre} {c.UsuarioRegistro.Apellido}"
            : string.Empty,
        Observaciones = c.Observaciones,
        Detalles = c.Detalles.Select(d => new DetalleCompraDto
        {
            ProductoId = d.ProductoId,
            NombreProducto = !string.IsNullOrWhiteSpace(d.Producto?.Variante) ? $"{d.Producto!.Nombre} – {d.Producto.Variante}" : d.Producto?.Nombre,
            Cantidad = d.Cantidad,
            PrecioUnitario = d.PrecioUnitario,
            Subtotal = d.Subtotal
        }).ToList()
    };
}
