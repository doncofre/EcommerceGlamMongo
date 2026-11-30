using Glam.Data.Entities;
using MongoDB.Bson;
using MongoDB.Driver;

namespace Glam.Data.Context;

/// <summary>
/// Prepara la base de datos al arrancar la API (reemplaza a EnsureCreated + migraciones).
/// Es idempotente: se puede ejecutar en cada arranque sin efectos secundarios.
///
/// 1. Crea las colecciones con intercalación en español sin distinguir mayúsculas
///    (igual que la collation CI_AS de SQL Server: "ADMIN@glam.com" == "admin@glam.com").
/// 2. Crea los índices (incluidos los únicos: email de usuario, código de cupón, etc.).
/// 3. Inserta los datos de referencia que falten (tipos de usuario, estados, métodos de pago...).
/// 4. Sincroniza los contadores de Ids con el mayor Id existente.
/// </summary>
public static class MongoInitializer
{
    /// <summary>Español, sin distinguir mayúsculas/minúsculas pero sí acentos (como CI_AS).</summary>
    public static readonly Collation CollationEs = new("es", strength: CollationStrength.Secondary);

    public static async Task InicializarAsync(GlamMongoClient mongo)
    {
        await mongo.ConectarAsync();

        using var ctx = new GlamDbContext(mongo);

        await CrearColeccionesAsync(ctx);
        await EliminarCursosAsync(ctx);
        await CrearIndicesAsync(ctx);
        await SembrarDatosDeReferenciaAsync(ctx);
        await SincronizarContadoresAsync(ctx);
    }

    // ─── 1. Colecciones ────────────────────────────────────────

    private static async Task CrearColeccionesAsync(GlamDbContext ctx)
    {
        var existentes = (await ctx.Database.ListCollectionNamesAsync()).ToList().ToHashSet();

        foreach (var set in ctx.TodosLosSets)
        {
            if (existentes.Contains(set.NombreColeccion)) continue;
            await ctx.Database.CreateCollectionAsync(set.NombreColeccion,
                new CreateCollectionOptions { Collation = CollationEs });
        }

        if (!existentes.Contains(GlamDbContext.ColeccionContadores))
            await ctx.Database.CreateCollectionAsync(GlamDbContext.ColeccionContadores);
    }

    /// <summary>
    /// Limpieza de bases creadas antes de quitar los cursos: borra sus colecciones,
    /// el contador de videos, el tipo de descuento "Por Curso" y los descuentos de ese tipo.
    /// </summary>
    private static async Task EliminarCursosAsync(GlamDbContext ctx)
    {
        await ctx.Database.DropCollectionAsync("cursos");
        await ctx.Database.DropCollectionAsync("usuariosCurso");
        await ctx.Database.GetCollection<BsonDocument>(GlamDbContext.ColeccionContadores)
            .DeleteOneAsync(new BsonDocument("_id", "cursos.videos"));
        await ctx.TiposDescuento.Collection.DeleteOneAsync(t => t.Id == 4);
        await ctx.Descuentos.Collection.DeleteManyAsync(d => d.TipoDescuentoId == 4);
    }

    // ─── 2. Índices ────────────────────────────────────────────

    private static async Task CrearIndicesAsync(GlamDbContext ctx)
    {
        await Indices(ctx.Usuarios,
            Unico(Builders<Usuario>.IndexKeys.Ascending(u => u.Email)),
            Simple(Builders<Usuario>.IndexKeys.Ascending(u => u.TokenConfirmacion)),
            Simple(Builders<Usuario>.IndexKeys.Ascending(u => u.TokenResetPassword)));

        await Indices(ctx.Productos,
            Simple(Builders<Producto>.IndexKeys.Ascending(p => p.CategoriaId)),
            Simple(Builders<Producto>.IndexKeys.Ascending(p => p.CodigoBarra)));

        await Indices(ctx.Categorias,
            Simple(Builders<Categoria>.IndexKeys.Ascending(c => c.CategoriaPadreId)));

        await Indices(ctx.Cupones,
            Unico(Builders<Cupon>.IndexKeys.Ascending(c => c.Codigo)));

        await Indices(ctx.Descuentos,
            Simple(Builders<Descuento>.IndexKeys.Ascending(d => d.Activo)));

        await Indices(ctx.Ventas,
            Simple(Builders<Venta>.IndexKeys.Descending(v => v.FechaVenta)),
            Simple(Builders<Venta>.IndexKeys.Ascending(v => v.UsuarioId).Descending(v => v.FechaVenta)),
            Simple(Builders<Venta>.IndexKeys.Ascending(v => v.EstadoVentaId)));

        await Indices(ctx.Pagos,
            Simple(Builders<Pago>.IndexKeys.Ascending(p => p.VentaId)),
            Simple(Builders<Pago>.IndexKeys.Ascending(p => p.TransaccionExternaId)));

        await Indices(ctx.Envios,
            Simple(Builders<Envio>.IndexKeys.Ascending(e => e.VentaId)));

        await Indices(ctx.Compras,
            Simple(Builders<Compra>.IndexKeys.Descending(c => c.FechaCompra)));

        await Indices(ctx.DireccionesEnvio,
            Simple(Builders<DireccionEnvio>.IndexKeys.Ascending(d => d.UsuarioId)));

        await Indices(ctx.RefreshTokens,
            Unico(Builders<RefreshToken>.IndexKeys.Ascending(rt => rt.Token)),
            Simple(Builders<RefreshToken>.IndexKeys.Ascending(rt => rt.UsuarioId)));

        await Indices(ctx.AuditLogs,
            Simple(Builders<AuditLog>.IndexKeys.Ascending(a => a.Entidad).Ascending(a => a.EntidadId)));
    }

    private static CreateIndexModel<T> Simple<T>(IndexKeysDefinition<T> keys) => new(keys);

    private static CreateIndexModel<T> Unico<T>(IndexKeysDefinition<T> keys) =>
        new(keys, new CreateIndexOptions { Unique = true });

    private static Task Indices<T>(MongoSet<T> set, params CreateIndexModel<T>[] indices) where T : class =>
        set.Collection.Indexes.CreateManyAsync(indices);

    // ─── 3. Datos de referencia ────────────────────────────────

    private static async Task SembrarDatosDeReferenciaAsync(GlamDbContext ctx)
    {
        await InsertarSiFaltan(ctx.TiposUsuario, t => t.Id,
            new TipoUsuario { Id = 1, Descripcion = "Administrador" },
            new TipoUsuario { Id = 2, Descripcion = "Empleado" },
            new TipoUsuario { Id = 3, Descripcion = "Mayorista" },
            new TipoUsuario { Id = 4, Descripcion = "Minorista" },
            new TipoUsuario { Id = 5, Descripcion = "Cliente Habitual" });

        await InsertarSiFaltan(ctx.TiposDescuento, t => t.Id,
            new TipoDescuento { Id = 1, Descripcion = "Global" },
            new TipoDescuento { Id = 2, Descripcion = "Por Categoría" },
            new TipoDescuento { Id = 3, Descripcion = "Por Tipo de Cliente" },
            new TipoDescuento { Id = 5, Descripcion = "Por Método de Pago" });

        await InsertarSiFaltan(ctx.TiposEstadoVenta, t => t.Id,
            new TipoEstadoVenta { Id = 1, Descripcion = "Pendiente" },
            new TipoEstadoVenta { Id = 2, Descripcion = "Completada" },
            new TipoEstadoVenta { Id = 3, Descripcion = "Cancelada" },
            new TipoEstadoVenta { Id = 4, Descripcion = "Reembolsada" });

        await InsertarSiFaltan(ctx.MetodosPago, m => m.Id,
            new MetodoPago { Id = 1, Descripcion = "Efectivo" },
            new MetodoPago { Id = 2, Descripcion = "Tarjeta Débito" },
            new MetodoPago { Id = 3, Descripcion = "Tarjeta Crédito" },
            new MetodoPago { Id = 4, Descripcion = "Mercado Pago" },
            new MetodoPago { Id = 5, Descripcion = "Transferencia Bancaria" },
            new MetodoPago { Id = 6, Descripcion = "QR", HabilitadoOnline = false });

        await InsertarSiFaltan(ctx.TiposEstadoPago, t => t.Id,
            new TipoEstadoPago { Id = 1, Descripcion = "Pendiente" },
            new TipoEstadoPago { Id = 2, Descripcion = "Aprobado" },
            new TipoEstadoPago { Id = 3, Descripcion = "Rechazado" },
            new TipoEstadoPago { Id = 4, Descripcion = "Reembolsado" });

        await InsertarSiFaltan(ctx.TiposEstadoEnvio, t => t.Id,
            new TipoEstadoEnvio { Id = 1, Descripcion = "Preparando" },
            new TipoEstadoEnvio { Id = 2, Descripcion = "Despachado" },
            new TipoEstadoEnvio { Id = 3, Descripcion = "Entregado" },
            new TipoEstadoEnvio { Id = 4, Descripcion = "Cancelado" });

        // Cuenta bancaria para transferencias: el admin la completa desde el panel
        await InsertarSiFaltan(ctx.ConfiguracionesSistema, c => c.Clave,
            new ConfiguracionSistema { Clave = "cuenta_bancaria_banco",   Valor = "" },
            new ConfiguracionSistema { Clave = "cuenta_bancaria_titular", Valor = "" },
            new ConfiguracionSistema { Clave = "cuenta_bancaria_cbu",     Valor = "" },
            new ConfiguracionSistema { Clave = "cuenta_bancaria_alias",   Valor = "" },
            new ConfiguracionSistema { Clave = "cuenta_bancaria_cuit",    Valor = "" });
    }

    /// <summary>Inserta solo los registros que no existen (no pisa cambios hechos desde el panel).</summary>
    private static async Task InsertarSiFaltan<T, TKey>(MongoSet<T> set, Func<T, TKey> clave, params T[] datos)
        where T : class
    {
        foreach (var dato in datos)
        {
            var filtro = new BsonDocument("_id", BsonValue.Create(clave(dato)));
            var doc = dato.ToBsonDocument();
            doc.Remove("_id"); // el _id sale del filtro al insertar
            await set.Collection.UpdateOneAsync(
                filtro,
                new BsonDocument("$setOnInsert", doc),
                new UpdateOptions { IsUpsert = true });
        }
    }

    // ─── 4. Contadores ─────────────────────────────────────────

    private static async Task SincronizarContadoresAsync(GlamDbContext ctx)
    {
        foreach (var set in ctx.TodosLosSets.Where(s => s.UsaContador))
        {
            var ultimo = await set.ColeccionRaw.Find(new BsonDocument())
                .Sort(new BsonDocument("_id", -1)).Limit(1).FirstOrDefaultAsync();
            if (ultimo != null)
                await ctx.AsegurarContadorAsync(set.NombreColeccion, ultimo["_id"].ToInt64());
        }

        await SincronizarEmbebidosAsync(ctx, ctx.Ventas.ColeccionRaw, "detalles", GlamDbContext.ContadorDetallesVenta);
        await SincronizarEmbebidosAsync(ctx, ctx.Compras.ColeccionRaw, "detalles", GlamDbContext.ContadorDetallesCompra);
    }

    private static async Task SincronizarEmbebidosAsync(
        GlamDbContext ctx, IMongoCollection<BsonDocument> coleccion, string campo, string contador)
    {
        var pipeline = new[]
        {
            new BsonDocument("$unwind", "$" + campo),
            new BsonDocument("$group", new BsonDocument
            {
                { "_id", BsonNull.Value },
                { "max", new BsonDocument("$max", $"${campo}._id") }
            })
        };

        var resultado = await coleccion.Aggregate<BsonDocument>(pipeline).FirstOrDefaultAsync();
        if (resultado != null && resultado["max"].IsNumeric)
            await ctx.AsegurarContadorAsync(contador, resultado["max"].ToInt64());
    }
}
