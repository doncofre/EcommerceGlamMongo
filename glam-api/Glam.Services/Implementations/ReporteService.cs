using Glam.Data.Context;
using Glam.Data.Entities;
using Glam.Data.Repositories.Interfaces;
using Glam.Services.DTOs.Reportes;
using Glam.Services.Interfaces;
using MongoDB.Driver;

namespace Glam.Services.Implementations;

/// <summary>
/// Reportes y estadísticas. Son consultas de solo lectura: se leen directamente de las
/// colecciones de MongoDB (sin seguimiento de cambios) y se agrupan en memoria.
/// </summary>
public class ReporteService : IReporteService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly GlamDbContext _context;

    public ReporteService(IUnitOfWork unitOfWork, GlamDbContext context)
    {
        _unitOfWork = unitOfWork;
        _context = context;
    }

    public async Task<ResumenDashboardDto> GetResumenDashboardAsync()
    {
        var ahora = DateTime.UtcNow;
        var hoy     = ahora.Date;
        var semana  = hoy.AddDays(-7);
        var mes     = new DateTime(ahora.Year, ahora.Month, 1, 0, 0, 0, DateTimeKind.Utc);

        // Estado 2 = Completada, Estado 1 = Pendiente
        var ventasCompletadas = await _context.Ventas.Collection
            .Find(v => v.EstadoVentaId == 2)
            .Project(v => new { v.FechaVenta, v.Total })
            .ToListAsync();

        var ventasMesLista = ventasCompletadas.Where(v => v.FechaVenta >= mes).ToList();

        var resumen = new ResumenDashboardDto
        {
            VentasHoy      = ventasCompletadas.Where(v => v.FechaVenta.Date == hoy).Sum(v => v.Total),
            VentasSemana   = ventasCompletadas.Where(v => v.FechaVenta >= semana).Sum(v => v.Total),
            VentasMes      = ventasMesLista.Sum(v => v.Total),
            TicketPromedio = ventasMesLista.Any() ? ventasMesLista.Average(v => v.Total) : 0,
            VentasPendientes = await _context.Ventas.CountAsync(v => v.EstadoVentaId == 1),
            ProductosSinStock = await _context.Productos.CountAsync(p => p.Activo && p.Stock == 0)
        };

        return resumen;
    }

    public async Task<ReporteVentasDto> GetReporteVentasAsync(DateTime desde, DateTime hasta)
    {
        var ventas = await _unitOfWork.Ventas.GetPorPeriodoAsync(desde, hasta);
        var ventasList = ventas.ToList();

        return new ReporteVentasDto
        {
            Desde = desde,
            Hasta = hasta,
            TotalVentas = ventasList.Count,
            TotalIngresos = ventasList.Where(v => v.EstadoVentaId == 2).Sum(v => v.Total),
            PromedioVenta = ventasList.Any() ? ventasList.Average(v => v.Total) : 0,
            VentasCanceladas = ventasList.Count(v => v.EstadoVentaId == 3)
        };
    }

    public async Task<IEnumerable<ProductoMasVendidoDto>> GetProductosMasVendidosAsync(
        DateTime desde, DateTime hasta, int top = 10)
    {
        // Detalles de las ventas completadas del período (vienen embebidos en cada venta)
        var detallesPorVenta = await _context.Ventas.Collection
            .Find(v => v.FechaVenta >= desde && v.FechaVenta <= hasta && v.EstadoVentaId == 2)
            .Project(v => v.Detalles)
            .ToListAsync();

        var agrupados = detallesPorVenta
            .SelectMany(d => d)
            .Where(d => d.ProductoId != null) // Los ítems libres no son productos del catálogo
            .GroupBy(d => d.ProductoId!.Value)
            .Select(g => new { ProductoId = g.Key, Cantidad = g.Sum(d => d.Cantidad), Total = g.Sum(d => d.Subtotal) })
            .OrderByDescending(x => x.Cantidad)
            .Take(top)
            .ToList();

        var ids = agrupados.Select(a => a.ProductoId).ToList();
        var productos = (await _context.Productos.Collection
                .Find(Builders<Producto>.Filter.In(p => p.Id, ids)).ToListAsync())
            .ToDictionary(p => p.Id);

        return agrupados
            .Where(a => productos.ContainsKey(a.ProductoId))
            .Select(a => new ProductoMasVendidoDto
            {
                ProductoId = a.ProductoId,
                Nombre = productos[a.ProductoId].Nombre,
                Marca = productos[a.ProductoId].Marca,
                CantidadVendida = a.Cantidad,
                TotalGenerado = a.Total
            })
            .ToList();
    }

    public async Task<IEnumerable<ClienteTopDto>> GetClientesTopAsync(int top = 10)
    {
        var pagina = await GetClientesRankingAsync(1, top);
        return pagina.Items;
    }

    public async Task<PaginaClientesDto> GetClientesRankingAsync(int pagina = 1, int porPagina = 20)
    {
        var ventas = await _context.Ventas.Collection
            .Find(v => v.EstadoVentaId == 2 && v.UsuarioId != null)
            .Project(v => new { v.UsuarioId, v.Total })
            .ToListAsync();

        var porCliente = ventas
            .GroupBy(v => v.UsuarioId!.Value)
            .Select(g => new { UsuarioId = g.Key, Cantidad = g.Count(), Total = g.Sum(v => v.Total) })
            .ToList();

        var usuarioIds = porCliente.Select(c => c.UsuarioId).ToList();
        var usuarios = (await _context.Usuarios.Collection
                .Find(Builders<Usuario>.Filter.In(u => u.Id, usuarioIds)).ToListAsync())
            .ToDictionary(u => u.Id);

        var ranking = porCliente
            .Where(c => usuarios.ContainsKey(c.UsuarioId))
            .Select(c => new ClienteTopDto
            {
                UsuarioId = c.UsuarioId,
                Nombre = $"{usuarios[c.UsuarioId].Nombre} {usuarios[c.UsuarioId].Apellido}",
                Email = usuarios[c.UsuarioId].Email,
                CantidadCompras = c.Cantidad,
                TotalGastado = c.Total
            })
            .OrderByDescending(c => c.TotalGastado)
            .ToList();

        var total = ranking.Count;
        var items = ranking.Skip((pagina - 1) * porPagina).Take(porPagina).ToList();

        return new PaginaClientesDto
        {
            Items = items,
            TotalItems = total,
            Pagina = pagina,
            PorPagina = porPagina,
            TotalPaginas = (int)Math.Ceiling(total / (double)porPagina)
        };
    }

    public async Task<EstadisticasVentasDto> GetEstadisticasAsync(DateTime desde, DateTime hasta)
    {
        var ventas = await _context.Ventas.Collection
            .Find(v => v.FechaVenta >= desde && v.FechaVenta <= hasta)
            .ToListAsync();

        var completadas = ventas.Where(v => v.EstadoVentaId == 2).ToList();

        // Ventas por método de pago (de pagos aprobados)
        var ventaIds = ventas.Select(v => v.Id).ToList();
        var pagosAprobados = await _context.Pagos.Collection
            .Find(Builders<Pago>.Filter.In(p => p.VentaId, ventaIds) & Builders<Pago>.Filter.Eq(p => p.EstadoPagoId, 2))
            .ToListAsync();
        var metodos = (await _context.MetodosPago.Collection.Find(Builders<MetodoPago>.Filter.Empty).ToListAsync())
            .ToDictionary(m => m.Id, m => m.Descripcion);

        var porMetodo = pagosAprobados
            .GroupBy(p => metodos.GetValueOrDefault(p.MetodoPagoId) ?? "Otro")
            .Select(g => new VentaPorMetodoPagoDto
            {
                MetodoPago = g.Key,
                CantidadVentas = g.Count(),
                Monto = g.Sum(p => p.Monto)
            })
            .OrderByDescending(x => x.Monto)
            .ToList();

        // Ventas por mes en el rango
        var meses = new[] { "", "Ene", "Feb", "Mar", "Abr", "May", "Jun", "Jul", "Ago", "Sep", "Oct", "Nov", "Dic" };
        var porMes = completadas
            .GroupBy(v => new { v.FechaVenta.Year, v.FechaVenta.Month })
            .Select(g => new VentaPorMesDto
            {
                Año = g.Key.Year,
                Mes = g.Key.Month,
                NombreMes = meses[g.Key.Month],
                CantidadVentas = g.Count(),
                MontoTotal = g.Sum(v => v.Total)
            })
            .OrderBy(x => x.Año).ThenBy(x => x.Mes)
            .ToList();

        return new EstadisticasVentasDto
        {
            Desde = desde,
            Hasta = hasta,
            TotalVentas = ventas.Count,
            MontoTotal = completadas.Sum(v => v.Total),
            TicketPromedio = completadas.Any() ? completadas.Average(v => v.Total) : 0,
            VentasCompletadas = completadas.Count,
            VentasPendientes = ventas.Count(v => v.EstadoVentaId == 1),
            VentasCanceladas = ventas.Count(v => v.EstadoVentaId == 3),
            PorMetodoPago = porMetodo,
            PorMes = porMes
        };
    }

    public async Task<List<VentaPorMesDto>> GetVentasAnualesAsync(int año)
    {
        var meses = new[] { "", "Enero", "Febrero", "Marzo", "Abril", "Mayo", "Junio",
                             "Julio", "Agosto", "Septiembre", "Octubre", "Noviembre", "Diciembre" };

        var (inicio, fin) = RangoAnual(año);
        var ventas = (await _context.Ventas.Collection
                .Find(v => v.FechaVenta >= inicio && v.FechaVenta < fin && v.EstadoVentaId == 2)
                .Project(v => new { v.FechaVenta, v.Total })
                .ToListAsync())
            .GroupBy(v => v.FechaVenta.Month)
            .Select(g => new { Mes = g.Key, Cantidad = g.Count(), Total = g.Sum(v => v.Total) })
            .ToList();

        // Rellenar los 12 meses (con 0 donde no hay ventas)
        return Enumerable.Range(1, 12).Select(m =>
        {
            var dato = ventas.FirstOrDefault(v => v.Mes == m);
            return new VentaPorMesDto
            {
                Año = año,
                Mes = m,
                NombreMes = meses[m],
                CantidadVentas = dato?.Cantidad ?? 0,
                MontoTotal = dato?.Total ?? 0
            };
        }).ToList();
    }

    public async Task<GastosResumenDto> GetGastosAnualesAsync(int año)
    {
        var meses = new[] { "", "Enero", "Febrero", "Marzo", "Abril", "Mayo", "Junio",
                             "Julio", "Agosto", "Septiembre", "Octubre", "Noviembre", "Diciembre" };

        var (inicio, fin) = RangoAnual(año);
        var compras = (await _context.Compras.Collection
                .Find(c => c.FechaCompra >= inicio && c.FechaCompra < fin)
                .Project(c => new { c.FechaCompra, c.Total })
                .ToListAsync())
            .GroupBy(c => c.FechaCompra.Month)
            .Select(g => new { Mes = g.Key, Cantidad = g.Count(), Total = g.Sum(c => c.Total) })
            .ToList();

        var porMes = Enumerable.Range(1, 12).Select(m =>
        {
            var dato = compras.FirstOrDefault(c => c.Mes == m);
            return new GastoPorMesDto
            {
                Mes = m,
                NombreMes = meses[m],
                Total = dato != null ? dato.Total ?? 0 : 0,
                CantidadCompras = dato?.Cantidad ?? 0
            };
        }).ToList();

        return new GastosResumenDto
        {
            Año = año,
            TotalAnual = porMes.Sum(m => m.Total),
            PorMes = porMes
        };
    }

    public async Task<ReporteIngresosPorMetodoPagoDto> GetIngresosPorMetodoPagoAsync(
        DateTime desde, DateTime hasta)
    {
        var ventaIds = await _context.Ventas.Collection
            .Find(v => v.FechaVenta >= desde && v.FechaVenta <= hasta)
            .Project(v => v.Id)
            .ToListAsync();

        // Solo pagos aprobados
        var pagos = await _context.Pagos.Collection
            .Find(Builders<Pago>.Filter.In(p => p.VentaId, ventaIds) & Builders<Pago>.Filter.Eq(p => p.EstadoPagoId, 2))
            .ToListAsync();
        var metodos = (await _context.MetodosPago.Collection.Find(Builders<MetodoPago>.Filter.Empty).ToListAsync())
            .ToDictionary(m => m.Id, m => m.Descripcion);

        var ingresos = pagos
            .GroupBy(p => p.MetodoPagoId)
            .Select(g => new IngresoMetodoPagoDto
            {
                MetodoPago = metodos.GetValueOrDefault(g.Key) ?? string.Empty,
                Total = g.Sum(p => p.Monto),
                CantidadTransacciones = g.Count()
            })
            .OrderByDescending(i => i.Total)
            .ToList();

        return new ReporteIngresosPorMetodoPagoDto { Ingresos = ingresos };
    }

    /// <summary>Rango [1 de enero del año, 1 de enero del año siguiente) en UTC.</summary>
    private static (DateTime Inicio, DateTime Fin) RangoAnual(int año) =>
        (new DateTime(año, 1, 1, 0, 0, 0, DateTimeKind.Utc), new DateTime(año + 1, 1, 1, 0, 0, 0, DateTimeKind.Utc));
}
