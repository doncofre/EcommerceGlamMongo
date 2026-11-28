using Glam.Data.Entities;
using Glam.Data.Repositories.Interfaces;
using Glam.Services.DTOs.Descuentos;
using Glam.Services.Exceptions;
using Glam.Services.Interfaces;

namespace Glam.Services.Implementations;

public class DescuentoService : IDescuentoService
{
    private readonly IUnitOfWork _unitOfWork;

    public DescuentoService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    /// <summary>
    /// Calcula el descuento final aplicando la regla de negocio:
    /// 1. Obtener todos los descuentos vigentes que aplican a esta compra.
    /// 2. Tomar solo el MAYOR descuento (no se acumulan).
    /// 3. Sumar el cupón por encima del descuento principal (si hay uno válido).
    /// </summary>
    public async Task<ResultadoDescuentoDto> CalcularDescuentoAsync(CalcularDescuentoDto request)
    {
        var ahora = DateTime.UtcNow;
        decimal mayorDescuento = 0;
        string? origenDescuento = null;

        // 1. Recolectar todos los descuentos aplicables
        var descuentosGlobales = await _unitOfWork.Descuentos.GetDescuentosVigentesAsync(ahora);
        // Solo son globales los que no tienen ningún campo de segmentación
        // TipoDescuentoId == 5 = "Por Método de Pago" → nunca es global, aunque MetodoPagoId esté nulo
        var descuentosGlobalesFiltrados = descuentosGlobales.Where(d =>
            d.TipoDescuentoId != 5 &&
            d.CategoriaId == null &&
            d.TipoUsuarioId == null &&
            d.CursoId == null &&
            d.MetodoPagoId == null);

        foreach (var d in descuentosGlobalesFiltrados)
        {
            if (d.Porcentaje > mayorDescuento)
            {
                mayorDescuento = d.Porcentaje;
                origenDescuento = "Global";
            }
        }

        // Descuento por tipo de cliente
        // Puede venir el UsuarioId (se busca su tipo) o el TipoUsuarioId directamente
        int? tipoUsuarioParaDescuento = request.TipoUsuarioId;
        if (!tipoUsuarioParaDescuento.HasValue && request.UsuarioId.HasValue)
        {
            var usuario = await _unitOfWork.Usuarios.GetByIdConTipoAsync(request.UsuarioId.Value);
            tipoUsuarioParaDescuento = usuario?.TipoUsuarioId;
        }

        if (tipoUsuarioParaDescuento.HasValue)
        {
            var descuentosCliente = await _unitOfWork.Descuentos
                .GetPorTipoUsuarioAsync(tipoUsuarioParaDescuento.Value, ahora);

            foreach (var d in descuentosCliente)
            {
                if (d.Porcentaje > mayorDescuento)
                {
                    mayorDescuento = d.Porcentaje;
                    origenDescuento = "TipoCliente";
                }
            }
        }

        // Descuento por categoría
        if (request.CategoriaId.HasValue)
        {
            var descuentosCategoria = await _unitOfWork.Descuentos
                .GetPorCategoriaAsync(request.CategoriaId.Value, ahora);

            foreach (var d in descuentosCategoria)
            {
                if (d.Porcentaje > mayorDescuento)
                {
                    mayorDescuento = d.Porcentaje;
                    origenDescuento = "Categoria";
                }
            }
        }

        // Descuento por método de pago (ej: 5% pagando con débito)
        if (request.MetodoPagoId.HasValue)
        {
            var todosDescuentos = await _unitOfWork.Descuentos.GetDescuentosVigentesAsync(ahora);
            var descuentosMetodo = todosDescuentos.Where(d =>
                d.MetodoPagoId == request.MetodoPagoId.Value &&
                d.TipoDescuentoId == 5); // Por Método de Pago

            foreach (var d in descuentosMetodo)
            {
                if (d.Porcentaje > mayorDescuento)
                {
                    mayorDescuento = d.Porcentaje;
                    origenDescuento = "MetodoPago";
                }
            }
        }

        // 2. Validar y aplicar el cupón (se SUMA al descuento principal)
        decimal porcentajeCupon = 0;
        string? codigoCuponAplicado = null;

        if (!string.IsNullOrWhiteSpace(request.CodigoCupon))
        {
            var esValido = await _unitOfWork.Cupones.EsValidoAsync(request.CodigoCupon, ahora);
            if (esValido)
            {
                var cupon = await _unitOfWork.Cupones.GetPorCodigoAsync(request.CodigoCupon);
                if (cupon != null)
                {
                    porcentajeCupon = cupon.Porcentaje;
                    codigoCuponAplicado = cupon.Codigo;
                }
            }
        }

        // 3. Calcular monto final
        decimal porcentajeTotal = mayorDescuento + porcentajeCupon;
        decimal montoFinal = request.MontoBase * (1 - porcentajeTotal / 100);

        return new ResultadoDescuentoDto
        {
            PorcentajeDescuentoPrincipal = mayorDescuento,
            OrigenDescuento = origenDescuento,
            PorcentajeCupon = porcentajeCupon,
            CodigoCupon = codigoCuponAplicado,
            PorcentajeTotal = porcentajeTotal,
            MontoFinal = Math.Round(montoFinal, 2)
        };
    }

    public async Task<IEnumerable<DescuentoDto>> GetTodosAsync()
    {
        var descuentos = await _unitOfWork.Descuentos.GetAllAsync();
        // Solo devolver los descuentos activos en la administración
        return descuentos.Where(d => d.Activo).Select(MapearDescuento);
    }

    public async Task<DescuentoDto> CrearAsync(CrearDescuentoDto dto)
    {
        var descuento = new Descuento
        {
            Descripcion = dto.Descripcion,
            Porcentaje = dto.Porcentaje,
            TipoDescuentoId = dto.TipoDescuentoId,
            CategoriaId = dto.CategoriaId,
            TipoUsuarioId = dto.TipoUsuarioId,
            CursoId = dto.CursoId,
            MetodoPagoId = dto.MetodoPagoId,
            FechaInicio = dto.FechaInicio,
            FechaFin = dto.FechaFin,
            Activo = true
        };

        await _unitOfWork.Descuentos.AddAsync(descuento);
        await _unitOfWork.SaveChangesAsync();

        return MapearDescuento(descuento);
    }

    public async Task<DescuentoDto> ActualizarAsync(int id, CrearDescuentoDto dto)
    {
        var descuento = await _unitOfWork.Descuentos.GetByIdAsync(id)
            ?? throw new NotFoundException("Descuento", id);

        descuento.Descripcion = dto.Descripcion;
        descuento.Porcentaje = dto.Porcentaje;
        descuento.TipoDescuentoId = dto.TipoDescuentoId;
        descuento.CategoriaId = dto.CategoriaId;
        descuento.TipoUsuarioId = dto.TipoUsuarioId;
        descuento.CursoId = dto.CursoId;
        descuento.MetodoPagoId = dto.MetodoPagoId;
        descuento.FechaInicio = dto.FechaInicio;
        descuento.FechaFin = dto.FechaFin;

        _unitOfWork.Descuentos.Update(descuento);
        await _unitOfWork.SaveChangesAsync();

        return MapearDescuento(descuento);
    }

    public async Task EliminarAsync(int id)
    {
        var descuento = await _unitOfWork.Descuentos.GetByIdAsync(id)
            ?? throw new NotFoundException("Descuento", id);

        _unitOfWork.Descuentos.Delete(descuento);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task<CuponDto?> ValidarCuponAsync(string codigo)
    {
        var cupon = await _unitOfWork.Cupones.GetPorCodigoAsync(codigo);
        if (cupon == null) return null;

        var esValido = await _unitOfWork.Cupones.EsValidoAsync(codigo, DateTime.UtcNow);
        if (!esValido) return null;

        return MapearCupon(cupon);
    }

    public async Task<IEnumerable<CuponDto>> GetTodosCuponesAsync()
    {
        var cupones = await _unitOfWork.Cupones.GetAllAsync();
        return cupones.Select(MapearCupon);
    }

    public async Task<CuponDto> CrearCuponAsync(CrearCuponDto dto)
    {
        var cupon = new Cupon
        {
            Codigo = dto.Codigo.ToUpper().Trim(),
            Porcentaje = dto.Porcentaje,
            UsoMaximo = dto.UsoMaximo,
            FechaInicio = dto.FechaInicio,
            FechaFin = dto.FechaFin,
            Activo = true
        };

        await _unitOfWork.Cupones.AddAsync(cupon);
        await _unitOfWork.SaveChangesAsync();

        return MapearCupon(cupon);
    }

    public async Task EliminarCuponAsync(int id)
    {
        var cupon = await _unitOfWork.Cupones.GetByIdAsync(id)
            ?? throw new NotFoundException("Cupón", id);

        _unitOfWork.Cupones.Delete(cupon);
        await _unitOfWork.SaveChangesAsync();
    }

    // Mapeos manuales
    private static DescuentoDto MapearDescuento(Descuento d) => new()
    {
        Id = d.Id,
        Descripcion = d.Descripcion,
        Porcentaje = d.Porcentaje,
        TipoDescuentoId = d.TipoDescuentoId,
        TipoDescuento = d.TipoDescuento?.Descripcion ?? string.Empty,
        Categoria = d.Categoria?.Nombre,
        TipoUsuario = d.TipoUsuario?.Descripcion,
        Curso = d.Curso?.Nombre,
        MetodoPago = d.MetodoPago?.Descripcion,
        MetodoPagoId = d.MetodoPagoId,
        FechaInicio = d.FechaInicio,
        FechaFin = d.FechaFin,
        Activo = d.Activo
    };

    private static CuponDto MapearCupon(Cupon c) => new()
    {
        Id = c.Id,
        Codigo = c.Codigo,
        Porcentaje = c.Porcentaje,
        UsoMaximo = c.UsoMaximo,
        UsoActual = c.UsoActual,
        FechaFin = c.FechaFin,
        Activo = c.Activo
    };
}
