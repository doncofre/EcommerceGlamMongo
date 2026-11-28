using Glam.Data.Context;
using Glam.Data.Entities;
using Glam.Data.Repositories.Interfaces;
using Glam.Services.DTOs.Descuentos;
using Glam.Services.DTOs.Ventas;
using Glam.Services.Exceptions;
using Glam.Services.Interfaces;

namespace Glam.Services.Implementations;

public class VentaService : IVentaService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IDescuentoService _descuentoService;
    private readonly GlamDbContext _context;

    public VentaService(IUnitOfWork unitOfWork, IDescuentoService descuentoService, GlamDbContext context)
    {
        _unitOfWork = unitOfWork;
        _descuentoService = descuentoService;
        _context = context;
    }

    public async Task<VentaDetalleDto?> GetByIdAsync(int id)
    {
        var venta = await _unitOfWork.Ventas.GetByIdConDetallesAsync(id);
        return venta == null ? null : MapearDetalle(venta);
    }

    public async Task<IEnumerable<VentaListadoDto>> GetPorUsuarioAsync(int usuarioId)
    {
        var ventas = await _unitOfWork.Ventas.GetPorUsuarioAsync(usuarioId);
        return ventas.Select(MapearListado);
    }

    public async Task<IEnumerable<VentaListadoDto>> GetPorPeriodoAsync(DateTime desde, DateTime hasta)
    {
        var ventas = await _unitOfWork.Ventas.GetPorPeriodoAsync(desde, hasta);
        return ventas.Select(MapearListado);
    }

    public async Task<IEnumerable<VentaListadoDto>> GetUltimasAsync(int cantidad)
    {
        var ventas = await _unitOfWork.Ventas.GetUltimasVentasAsync(cantidad);
        return ventas.Select(MapearListado);
    }

    public async Task<VentaDetalleDto> CrearAsync(CrearVentaDto dto, int? usuarioId)
    {
        // 1. Validar y obtener todos los productos
        var detalles = new List<DetalleVenta>();
        decimal subtotal = 0;

        foreach (var item in dto.Items)
        {
            if (item.Cantidad <= 0)
                throw new BusinessException("La cantidad de cada ítem debe ser mayor a cero.");

            // Ítem libre (servicio o concepto no cargado): solo en ventas locales, sin stock
            if (item.ProductoId is null)
            {
                if (!dto.EsVentaLocal)
                    throw new BusinessException("Los ítems libres solo se permiten en ventas locales.");
                var descripcion = item.Descripcion?.Trim();
                if (string.IsNullOrEmpty(descripcion))
                    throw new BusinessException("El ítem libre necesita una descripción.");
                if (descripcion.Length > 200)
                    throw new BusinessException("La descripción del ítem libre no puede superar 200 caracteres.");
                if (item.PrecioUnitario is null || item.PrecioUnitario <= 0)
                    throw new BusinessException($"El ítem '{descripcion}' necesita un precio mayor a cero.");

                var subtotalLibre = Math.Round(item.PrecioUnitario.Value * item.Cantidad, 2);
                subtotal += subtotalLibre;
                detalles.Add(new DetalleVenta
                {
                    ProductoId = null,
                    Descripcion = descripcion,
                    Cantidad = item.Cantidad,
                    PrecioCompra = 0,
                    PrecioVenta = item.PrecioUnitario.Value,
                    Subtotal = subtotalLibre
                });
                continue;
            }

            var producto = await _unitOfWork.Productos.GetByIdConDetallesAsync(item.ProductoId.Value)
                ?? throw new NotFoundException($"Producto con Id {item.ProductoId} no encontrado.");

            if (!producto.Activo)
                throw new BusinessException($"El producto '{producto.Nombre}' no está disponible.");

            if (producto.Stock < item.Cantidad)
                throw new BusinessException(
                    $"Stock insuficiente para '{producto.Nombre}'. Stock disponible: {producto.Stock}.");

            // Calcular subtotal del ítem considerando el descuento propio del producto
            decimal precioConDescuento = producto.PrecioVenta;
            if (producto.Descuento.HasValue && producto.Descuento > 0)
                precioConDescuento = producto.PrecioVenta * (1 - producto.Descuento.Value / 100);

            decimal subtotalItem = Math.Round(precioConDescuento * item.Cantidad, 2);
            subtotal += subtotalItem;

            detalles.Add(new DetalleVenta
            {
                ProductoId = item.ProductoId,
                Cantidad = item.Cantidad,
                PrecioCompra = producto.Costo ?? 0,
                PrecioVenta = producto.PrecioVenta,
                Descuento = producto.Descuento,
                Subtotal = subtotalItem
            });
        }

        // El usuarioId real viene del JWT (parámetro del método), no del body del request.
        // dto.UsuarioId es un fallback por compatibilidad con ventas locales sin sesión.
        var idUsuarioEfectivo = usuarioId ?? dto.UsuarioId;

        // 2. Calcular descuentos (regla de negocio: mayor descuento + cupón)
        var resultadoDescuento = await _descuentoService.CalcularDescuentoAsync(new CalcularDescuentoDto
        {
            UsuarioId = idUsuarioEfectivo,
            CodigoCupon = dto.CodigoCupon,
            MetodoPagoId = dto.MetodoPagoId,
            MontoBase = subtotal
        });

        // Descuento manual del vendedor: reemplaza el automático (pero mantiene el cupón)
        if (dto.DescuentoManual.HasValue && dto.DescuentoManual.Value > 0)
        {
            var pctManual = dto.DescuentoManual.Value;
            var pctCupon = resultadoDescuento.PorcentajeCupon;
            var pctTotal = Math.Min(pctManual + pctCupon, 100);
            resultadoDescuento = new DTOs.Descuentos.ResultadoDescuentoDto
            {
                PorcentajeDescuentoPrincipal = pctManual,
                OrigenDescuento = "Manual",
                PorcentajeCupon = pctCupon,
                CodigoCupon = resultadoDescuento.CodigoCupon,
                PorcentajeTotal = pctTotal,
                MontoFinal = Math.Round(subtotal * (1 - pctTotal / 100), 2)
            };
        }

        // 3. Crear la venta
        var venta = new Venta
        {
            UsuarioId = idUsuarioEfectivo,
            FechaVenta = DateTime.UtcNow,
            Subtotal = subtotal,
            DescuentoPrincipal = resultadoDescuento.PorcentajeDescuentoPrincipal,
            OrigenDescuento = resultadoDescuento.OrigenDescuento,
            DescuentoCupon = resultadoDescuento.PorcentajeCupon > 0 ? resultadoDescuento.PorcentajeCupon : null,
            Total = resultadoDescuento.MontoFinal,
            // Ventas locales se crean directamente como Completadas (el producto
            // ya fue entregado y cobrado en el momento). Las ventas online quedan
            // en Pendiente hasta confirmación de pago/envío.
            EstadoVentaId = dto.EsVentaLocal ? 2 : 1,
            EsVentaLocal = dto.EsVentaLocal,
            Observaciones = dto.Observaciones,
            Detalles = detalles
        };

        // Vincular el cupón si se usó uno e incrementar su contador de usos
        if (!string.IsNullOrWhiteSpace(resultadoDescuento.CodigoCupon))
        {
            var cupon = await _unitOfWork.Cupones.GetPorCodigoAsync(resultadoDescuento.CodigoCupon);
            if (cupon != null)
            {
                venta.CuponId = cupon.Id;
                cupon.UsoActual++;
                // Solo desactivar el cupón si alcanzó el límite de usos configurado
                if (cupon.UsoMaximo.HasValue && cupon.UsoActual >= cupon.UsoMaximo.Value)
                    cupon.Activo = false;
                _unitOfWork.Cupones.Update(cupon);
            }
        }

        await _unitOfWork.Ventas.AddAsync(venta);

        // 4. Descontar el stock de cada producto vendido
        foreach (var item in dto.Items.Where(i => i.ProductoId.HasValue))
        {
            var producto = await _unitOfWork.Productos.GetByIdAsync(item.ProductoId!.Value);
            if (producto != null)
            {
                producto.Stock -= item.Cantidad;
                _unitOfWork.Productos.Update(producto);
            }
        }

        // 5. Crear el registro de pago como pendiente
        var pago = new Pago
        {
            MetodoPagoId = dto.MetodoPagoId,
            EstadoPagoId = 1, // Pendiente
            Monto = resultadoDescuento.MontoFinal,
            FechaPago = DateTime.UtcNow
        };
        venta.Pagos.Add(pago);

        await _unitOfWork.SaveChangesAsync();

        // 6. Crear el registro de envío si el cliente seleccionó una dirección
        if (dto.DireccionEnvioId.HasValue && !dto.EsVentaLocal)
        {
            var envio = new Envio
            {
                VentaId = venta.Id,
                DireccionEnvioId = dto.DireccionEnvioId.Value,
                EstadoEnvioId = 1 // Preparando
            };
            _context.Envios.Add(envio);
            await _context.SaveChangesAsync();
        }

        // Recargar con todas las relaciones para el response
        var ventaCompleta = await _unitOfWork.Ventas.GetByIdConDetallesAsync(venta.Id)
            ?? throw new BusinessException("Error al obtener la venta creada.");

        return MapearDetalle(ventaCompleta);
    }

    public async Task<VentaDetalleDto> ActualizarEstadoEnvioAsync(int ventaId, ActualizarEstadoEnvioDto dto)
    {
        var envio = await _context.Envios.FirstOrDefaultAsync(e => e.VentaId == ventaId)
            ?? throw new NotFoundException($"La venta #{ventaId} no tiene un envío registrado.");

        envio.EstadoEnvioId = dto.EstadoEnvioId;

        if (!string.IsNullOrWhiteSpace(dto.NroSeguimiento))
            envio.NroSeguimiento = dto.NroSeguimiento;

        if (dto.FechaEstimada.HasValue)
            envio.FechaEstimada = dto.FechaEstimada;

        // Marcar fecha de entrega cuando el estado pasa a "Entregado" (3)
        if (dto.EstadoEnvioId == 3 && envio.FechaEntrega == null)
            envio.FechaEntrega = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        var ventaCompleta = await _unitOfWork.Ventas.GetByIdConDetallesAsync(ventaId)
            ?? throw new NotFoundException("Venta", ventaId);

        return MapearDetalle(ventaCompleta);
    }

    public async Task<VentaDetalleDto> CambiarEstadoAsync(int id, int nuevoEstadoId, int usuarioId)
    {
        var venta = await _unitOfWork.Ventas.GetByIdConDetallesAsync(id)
            ?? throw new NotFoundException("Venta", id);

        venta.EstadoVentaId = nuevoEstadoId;
        _unitOfWork.Ventas.Update(venta);

        await _unitOfWork.AuditLogs.RegistrarAsync(new AuditLog
        {
            UsuarioId = usuarioId,
            Accion = "CambioEstadoVenta",
            Entidad = "Venta",
            EntidadId = id,
            ValorNuevo = nuevoEstadoId.ToString(),
            Fecha = DateTime.UtcNow
        });

        await _unitOfWork.SaveChangesAsync();

        // Recargar para que el estado (descripción) refleje el nuevo EstadoVentaId
        return MapearDetalle(await _unitOfWork.Ventas.GetByIdConDetallesAsync(id) ?? venta);
    }

    // Mapeos manuales
    private static VentaListadoDto MapearListado(Venta v) => new()
    {
        Id = v.Id,
        UsuarioId = v.UsuarioId,
        FechaVenta = v.FechaVenta,
        Total = v.Total,
        EstadoVentaId = v.EstadoVentaId,
        EstadoVenta = v.EstadoVenta?.Descripcion ?? string.Empty,
        EsVentaLocal = v.EsVentaLocal,
        NombreCliente = v.Usuario != null ? $"{v.Usuario.Nombre} {v.Usuario.Apellido}" : null,
        CantidadItems = v.Detalles?.Sum(d => d.Cantidad) ?? 0
    };

    private static VentaDetalleDto MapearDetalle(Venta v) => new()
    {
        Id = v.Id,
        UsuarioId = v.UsuarioId,
        FechaVenta = v.FechaVenta,
        Total = v.Total,
        EstadoVentaId = v.EstadoVentaId,
        EstadoVenta = v.EstadoVenta?.Descripcion ?? string.Empty,
        EsVentaLocal = v.EsVentaLocal,
        NombreCliente = v.Usuario != null ? $"{v.Usuario.Nombre} {v.Usuario.Apellido}" : "Cliente anónimo",
        Subtotal = v.Subtotal,
        DescuentoPrincipal = v.DescuentoPrincipal,
        OrigenDescuento = v.OrigenDescuento,
        DescuentoCupon = v.DescuentoCupon,
        CodigoCupon = v.Cupon?.Codigo,
        Observaciones = v.Observaciones,
        Detalles = v.Detalles.Select(d => new DetalleVentaDto
        {
            ProductoId = d.ProductoId,
            NombreProducto = !string.IsNullOrWhiteSpace(d.Producto?.Variante) ? $"{d.Producto!.Nombre} – {d.Producto.Variante}" : d.Producto?.Nombre ?? d.Descripcion,
            Cantidad = d.Cantidad,
            PrecioVenta = d.PrecioVenta,
            Descuento = d.Descuento,
            Subtotal = d.Subtotal
        }).ToList(),
        Pagos = v.Pagos.Select(p => new PagoDto
        {
            Id = p.Id,
            MetodoPago = p.MetodoPago?.Descripcion ?? string.Empty,
            EstadoPago = p.EstadoPago?.Descripcion ?? string.Empty,
            Monto = p.Monto,
            FechaPago = p.FechaPago
        }).ToList(),
        Envio = v.Envio == null ? null : new EnvioDto
        {
            Id = v.Envio.Id,
            EstadoEnvioId = v.Envio.EstadoEnvioId,
            EstadoEnvio = v.Envio.EstadoEnvio?.Descripcion ?? string.Empty,
            NroSeguimiento = v.Envio.NroSeguimiento,
            FechaEstimada = v.Envio.FechaEstimada,
            FechaEntrega = v.Envio.FechaEntrega,
            Calle = v.Envio.DireccionEnvio?.Calle,
            Ciudad = v.Envio.DireccionEnvio?.Ciudad,
            Provincia = v.Envio.DireccionEnvio?.Provincia,
            CodigoPostal = v.Envio.DireccionEnvio?.CodigoPostal,
            Piso = v.Envio.DireccionEnvio?.Piso,
        }
    };
}
