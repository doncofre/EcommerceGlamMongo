using Glam.Data.Entities;
using MongoDB.Bson;
using MongoDB.Driver;

namespace Glam.Data.Context;

/// <summary>
/// Contexto principal de la base de datos (MongoDB).
///
/// Reemplaza al DbContext de EF Core manteniendo el mismo modo de uso:
/// - Una propiedad por colección (Productos, Ventas, Usuarios...).
/// - Las entidades leídas quedan seguidas: si se modifican, SaveChangesAsync() las guarda.
/// - Add/Update/Remove quedan pendientes hasta SaveChangesAsync().
/// - Los Ids siguen siendo numéricos (int) y autoincrementales, generados con una
///   colección de contadores. Así el frontend y la app mobile no cambian en nada.
/// - Si el servidor lo permite (replica set / Atlas), SaveChangesAsync() guarda todo
///   en una única transacción: o se guarda todo, o nada.
///
/// Se registra como Scoped (una instancia por request HTTP), igual que el DbContext.
/// </summary>
public class GlamDbContext : IDisposable
{
    /// <summary>Colección donde se guardan los contadores de Ids autoincrementales.</summary>
    public const string ColeccionContadores = "contadores";

    // Contadores para los Ids de los elementos embebidos
    internal const string ContadorDetallesVenta  = "ventas.detalles";
    internal const string ContadorDetallesCompra = "compras.detalles";
    internal const string ContadorVideos         = "cursos.videos";

    private readonly GlamMongoClient _mongo;
    private readonly IMongoCollection<BsonDocument> _contadores;

    // Change tracker
    private readonly List<Entrada> _entradas = new();
    private readonly Dictionary<object, Entrada> _porReferencia = new(ReferenceEqualityComparer.Instance);
    private readonly Dictionary<(Type, object), Entrada> _porClave = new();

    public GlamDbContext(GlamMongoClient mongo)
    {
        _mongo = mongo;
        var db = mongo.Database;
        _contadores = db.GetCollection<BsonDocument>(ColeccionContadores);

        Categorias             = new(this, db, "categorias");
        Proveedores            = new(this, db, "proveedores");
        Productos              = new(this, db, "productos");
        TiposUsuario           = new(this, db, "tiposUsuario");
        Usuarios               = new(this, db, "usuarios");
        DireccionesEnvio       = new(this, db, "direccionesEnvio");
        TiposDescuento         = new(this, db, "tiposDescuento");
        Descuentos             = new(this, db, "descuentos");
        Cupones                = new(this, db, "cupones");
        TiposEstadoVenta       = new(this, db, "tiposEstadoVenta");
        Ventas                 = new(this, db, "ventas");
        MetodosPago            = new(this, db, "metodosPago");
        TiposEstadoPago        = new(this, db, "tiposEstadoPago");
        Pagos                  = new(this, db, "pagos");
        Compras                = new(this, db, "compras");
        TiposEstadoEnvio       = new(this, db, "tiposEstadoEnvio");
        Envios                 = new(this, db, "envios");
        Cursos                 = new(this, db, "cursos");
        UsuariosCurso          = new(this, db, "usuariosCurso");
        AuditLogs              = new(this, db, "auditLogs");
        RefreshTokens          = new(this, db, "refreshTokens");
        ConfiguracionesSistema = new(this, db, "configuracionesSistema");
    }

    public IMongoDatabase Database => _mongo.Database;

    // --- Colecciones ---
    // DetalleVenta, DetalleCompra y Video no tienen colección propia:
    // viven embebidos en Venta.Detalles, Compra.Detalles y Curso.Videos.

    public MongoSet<Categoria> Categorias { get; }
    public MongoSet<Proveedor> Proveedores { get; }
    public MongoSet<Producto> Productos { get; }
    public MongoSet<TipoUsuario> TiposUsuario { get; }
    public MongoSet<Usuario> Usuarios { get; }
    public MongoSet<DireccionEnvio> DireccionesEnvio { get; }
    public MongoSet<TipoDescuento> TiposDescuento { get; }
    public MongoSet<Descuento> Descuentos { get; }
    public MongoSet<Cupon> Cupones { get; }
    public MongoSet<TipoEstadoVenta> TiposEstadoVenta { get; }
    public MongoSet<Venta> Ventas { get; }
    public MongoSet<MetodoPago> MetodosPago { get; }
    public MongoSet<TipoEstadoPago> TiposEstadoPago { get; }
    public MongoSet<Pago> Pagos { get; }
    public MongoSet<Compra> Compras { get; }
    public MongoSet<TipoEstadoEnvio> TiposEstadoEnvio { get; }
    public MongoSet<Envio> Envios { get; }
    public MongoSet<Curso> Cursos { get; }
    public MongoSet<UsuarioCurso> UsuariosCurso { get; }
    public MongoSet<AuditLog> AuditLogs { get; }
    public MongoSet<RefreshToken> RefreshTokens { get; }
    public MongoSet<ConfiguracionSistema> ConfiguracionesSistema { get; }

    internal IEnumerable<IMongoSetInterno> TodosLosSets => new IMongoSetInterno[]
    {
        Categorias, Proveedores, Productos, TiposUsuario, Usuarios, DireccionesEnvio,
        TiposDescuento, Descuentos, Cupones, TiposEstadoVenta, Ventas, MetodosPago,
        TiposEstadoPago, Pagos, Compras, TiposEstadoEnvio, Envios, Cursos, UsuariosCurso,
        AuditLogs, RefreshTokens, ConfiguracionesSistema
    };

    // =====================================================================
    // CHANGE TRACKER
    // =====================================================================

    private enum Estado { SinCambios, Agregada, Modificada, Eliminada }

    private sealed class Entrada
    {
        public required object Entidad;
        public required IMongoSetInterno Set;
        public BsonDocument? Snapshot;
        public Estado Estado;
    }

    internal T? BuscarSeguida<T>(object id) where T : class =>
        _porClave.TryGetValue((typeof(T), id), out var e) && e.Estado != Estado.Eliminada ? (T)e.Entidad : null;

    /// <summary>
    /// Registra una entidad leída de la base. Si ya había una instancia con el mismo Id
    /// en el contexto, devuelve esa (resolución de identidad, igual que EF Core).
    /// </summary>
    internal T Seguir<T>(MongoSet<T> set, T entidad) where T : class
    {
        if (_porReferencia.ContainsKey(entidad)) return entidad;

        var clave = ((IMongoSetInterno)set).GetKey(entidad)!;
        if (_porClave.TryGetValue((typeof(T), clave), out var existente))
            return (T)existente.Entidad;

        var entrada = new Entrada
        {
            Entidad = entidad,
            Set = set,
            Snapshot = ((IMongoSetInterno)set).ABson(entidad),
            Estado = Estado.SinCambios
        };
        Registrar(entrada, clave);
        return entidad;
    }

    internal void MarcarAgregada(IMongoSetInterno set, object entidad)
    {
        if (_porReferencia.TryGetValue(entidad, out var existente))
        {
            if (existente.Estado == Estado.Eliminada) existente.Estado = Estado.Modificada;
            return;
        }

        var entrada = new Entrada { Entidad = entidad, Set = set, Estado = Estado.Agregada };
        Registrar(entrada, set.KeyEsDefault(entidad) ? null : set.GetKey(entidad));
    }

    internal void MarcarModificada(IMongoSetInterno set, object entidad)
    {
        if (_porReferencia.TryGetValue(entidad, out var existente))
        {
            if (existente.Estado == Estado.SinCambios) existente.Estado = Estado.Modificada;
            return;
        }

        // Entidad no seguida: sin Id → es nueva; con Id → se reemplaza el documento completo
        if (set.KeyEsDefault(entidad)) { MarcarAgregada(set, entidad); return; }

        var clave = set.GetKey(entidad)!;
        if (_porClave.TryGetValue((set.Tipo, clave), out var otra))
            Desregistrar(otra);

        Registrar(new Entrada { Entidad = entidad, Set = set, Estado = Estado.Modificada }, clave);
    }

    internal void MarcarEliminada(IMongoSetInterno set, object entidad)
    {
        if (_porReferencia.TryGetValue(entidad, out var existente))
        {
            if (existente.Estado == Estado.Agregada) Desregistrar(existente);
            else existente.Estado = Estado.Eliminada;
            return;
        }

        if (set.KeyEsDefault(entidad)) return;
        var clave = set.GetKey(entidad)!;
        if (_porClave.TryGetValue((set.Tipo, clave), out var otra))
        {
            otra.Estado = Estado.Eliminada;
            return;
        }
        Registrar(new Entrada { Entidad = entidad, Set = set, Estado = Estado.Eliminada }, clave);
    }

    private void Registrar(Entrada entrada, object? clave)
    {
        _entradas.Add(entrada);
        _porReferencia[entrada.Entidad] = entrada;
        if (clave != null) _porClave[(entrada.Set.Tipo, clave)] = entrada;
    }

    private void Desregistrar(Entrada entrada)
    {
        _entradas.Remove(entrada);
        _porReferencia.Remove(entrada.Entidad);
        var clave = entrada.Set.KeyEsDefault(entrada.Entidad) ? null : entrada.Set.GetKey(entrada.Entidad);
        if (clave != null && _porClave.TryGetValue((entrada.Set.Tipo, clave), out var e) && e == entrada)
            _porClave.Remove((entrada.Set.Tipo, clave));
    }

    // =====================================================================
    // SAVE CHANGES
    // =====================================================================

    /// <summary>
    /// Guarda en MongoDB todos los cambios pendientes: entidades agregadas, eliminadas
    /// y cualquier entidad seguida cuyo contenido haya cambiado.
    /// Devuelve la cantidad de documentos escritos.
    /// </summary>
    public async Task<int> SaveChangesAsync()
    {
        DetectarEntidadesNuevasEnGrafo();
        await AsignarIdsAsync();
        AjustarClavesForaneas();
        await AsignarIdsEmbebidosAsync();

        // Armar las operaciones de escritura agrupadas por colección
        var operaciones = new Dictionary<IMongoSetInterno, List<WriteModel<BsonDocument>>>();
        var nuevosSnapshots = new List<(Entrada Entrada, BsonDocument? Doc)>();
        var clavesExplicitas = new List<(string Coleccion, long Valor)>();

        foreach (var e in _entradas.ToList())
        {
            WriteModel<BsonDocument>? op = null;
            BsonDocument? doc = null;
            var clave = e.Set.GetKey(e.Entidad)!;
            var filtro = new BsonDocument("_id", BsonValue.Create(clave));

            switch (e.Estado)
            {
                case Estado.Agregada:
                    doc = e.Set.ABson(e.Entidad);
                    op = new InsertOneModel<BsonDocument>(doc);
                    break;

                case Estado.Eliminada:
                    op = new DeleteOneModel<BsonDocument>(filtro);
                    break;

                default:
                    doc = e.Set.ABson(e.Entidad);
                    if (e.Estado == Estado.Modificada || !doc.Equals(e.Snapshot))
                        op = new ReplaceOneModel<BsonDocument>(filtro, doc);
                    break;
            }

            if (op == null) continue;
            if (!operaciones.TryGetValue(e.Set, out var lista))
                operaciones[e.Set] = lista = new List<WriteModel<BsonDocument>>();
            lista.Add(op);
            nuevosSnapshots.Add((e, doc));
        }

        if (operaciones.Count == 0) return 0;

        var total = operaciones.Sum(o => o.Value.Count);

        if (_mongo.SoportaTransacciones)
        {
            using var session = await _mongo.Client.StartSessionAsync();
            await session.WithTransactionAsync(async (s, ct) =>
            {
                foreach (var (set, ops) in operaciones)
                    await set.ColeccionRaw.BulkWriteAsync(s, ops, new BulkWriteOptions { IsOrdered = true }, ct);
                return true;
            });
        }
        else
        {
            foreach (var (set, ops) in operaciones)
                await set.ColeccionRaw.BulkWriteAsync(ops, new BulkWriteOptions { IsOrdered = true });
        }

        // Todo guardado: actualizar el estado del change tracker
        foreach (var (e, doc) in nuevosSnapshots)
        {
            if (e.Estado == Estado.Eliminada)
            {
                Desregistrar(e);
                continue;
            }

            if (e.Estado == Estado.Agregada && e.Set.UsaContador)
                clavesExplicitas.Add((e.Set.NombreColeccion, Convert.ToInt64(e.Set.GetKey(e.Entidad))));

            e.Estado = Estado.SinCambios;
            e.Snapshot = doc;
            _porClave[(e.Set.Tipo, e.Set.GetKey(e.Entidad)!)] = e;
        }

        // Si se insertó algún documento con Id explícito, el contador no puede quedar por debajo
        foreach (var grupo in clavesExplicitas.GroupBy(c => c.Coleccion))
            await AsegurarContadorAsync(grupo.Key, grupo.Max(c => c.Valor));

        return total;
    }

    /// <summary>
    /// Igual que EF Core: si se agrega un pago a venta.Pagos (o un envío a venta.Envio)
    /// sin agregarlo explícitamente a su colección, se detecta y se inserta.
    /// </summary>
    private void DetectarEntidadesNuevasEnGrafo()
    {
        foreach (var e in _entradas.ToList())
        {
            if (e.Estado == Estado.Eliminada || e.Entidad is not Venta venta) continue;

            foreach (var pago in venta.Pagos)
                if (!_porReferencia.ContainsKey(pago)) Pagos.Add(pago);

            if (venta.Envio != null && !_porReferencia.ContainsKey(venta.Envio))
                Envios.Add(venta.Envio);
        }
    }

    /// <summary>Asigna Ids autoincrementales a las entidades nuevas (equivalente a IDENTITY de SQL).</summary>
    private async Task AsignarIdsAsync()
    {
        var sinId = _entradas
            .Where(e => e.Estado == Estado.Agregada && e.Set.UsaContador && e.Set.KeyEsDefault(e.Entidad))
            .GroupBy(e => e.Set);

        foreach (var grupo in sinId)
        {
            var lista = grupo.ToList();
            var desde = await ReservarIdsAsync(grupo.Key.NombreColeccion, lista.Count);
            for (var i = 0; i < lista.Count; i++)
            {
                lista[i].Set.SetKey(lista[i].Entidad, desde + i);
                _porClave[(lista[i].Set.Tipo, lista[i].Set.GetKey(lista[i].Entidad)!)] = lista[i];
            }
        }
    }

    /// <summary>Completa las claves foráneas que dependen de Ids recién generados.</summary>
    private void AjustarClavesForaneas()
    {
        foreach (var e in _entradas)
        {
            if (e.Estado == Estado.Eliminada || e.Entidad is not Venta venta) continue;
            foreach (var pago in venta.Pagos)
                if (pago.VentaId == 0) pago.VentaId = venta.Id;
            if (venta.Envio != null && venta.Envio.VentaId == 0)
                venta.Envio.VentaId = venta.Id;
        }
    }

    /// <summary>Asigna Ids a los elementos embebidos nuevos (detalles de venta/compra, videos).</summary>
    private async Task AsignarIdsEmbebidosAsync()
    {
        var detallesVenta  = new List<DetalleVenta>();
        var detallesCompra = new List<DetalleCompra>();
        var videos         = new List<Video>();

        foreach (var e in _entradas.Where(x => x.Estado != Estado.Eliminada))
        {
            switch (e.Entidad)
            {
                case Venta v:
                    foreach (var d in v.Detalles) { d.VentaId = v.Id; if (d.Id == 0) detallesVenta.Add(d); }
                    break;
                case Compra c:
                    foreach (var d in c.Detalles) { d.CompraId = c.Id; if (d.Id == 0) detallesCompra.Add(d); }
                    break;
                case Curso c:
                    foreach (var v in c.Videos) { v.CursoId = c.Id; if (v.Id == 0) videos.Add(v); }
                    break;
            }
        }

        if (detallesVenta.Count > 0)
        {
            var desde = await ReservarIdsAsync(ContadorDetallesVenta, detallesVenta.Count);
            for (var i = 0; i < detallesVenta.Count; i++) detallesVenta[i].Id = checked((int)(desde + i));
        }
        if (detallesCompra.Count > 0)
        {
            var desde = await ReservarIdsAsync(ContadorDetallesCompra, detallesCompra.Count);
            for (var i = 0; i < detallesCompra.Count; i++) detallesCompra[i].Id = checked((int)(desde + i));
        }
        if (videos.Count > 0)
        {
            var desde = await ReservarIdsAsync(ContadorVideos, videos.Count);
            for (var i = 0; i < videos.Count; i++) videos[i].Id = checked((int)(desde + i));
        }
    }

    /// <summary>Reserva un bloque de Ids consecutivos y devuelve el primero.</summary>
    private async Task<long> ReservarIdsAsync(string contador, int cantidad)
    {
        var resultado = await _contadores.FindOneAndUpdateAsync(
            new BsonDocument("_id", contador),
            new BsonDocument("$inc", new BsonDocument("seq", (long)cantidad)),
            new FindOneAndUpdateOptions<BsonDocument> { IsUpsert = true, ReturnDocument = ReturnDocument.After });

        return resultado["seq"].ToInt64() - cantidad + 1;
    }

    /// <summary>Garantiza que el contador sea al menos <paramref name="valor"/>.</summary>
    internal Task AsegurarContadorAsync(string contador, long valor) =>
        _contadores.UpdateOneAsync(
            new BsonDocument("_id", contador),
            new BsonDocument("$max", new BsonDocument("seq", valor)),
            new UpdateOptions { IsUpsert = true });

    public void Dispose()
    {
        // El MongoClient es singleton: no hay conexión que cerrar por request.
        _entradas.Clear();
        _porReferencia.Clear();
        _porClave.Clear();
        GC.SuppressFinalize(this);
    }
}
