using System.Linq.Expressions;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Driver;

namespace Glam.Data.Context;

/// <summary>Parte no genérica de MongoSet, usada por el change tracker de GlamDbContext.</summary>
internal interface IMongoSetInterno
{
    Type Tipo { get; }
    string NombreColeccion { get; }
    IMongoCollection<BsonDocument> ColeccionRaw { get; }
    bool UsaContador { get; }
    object? GetKey(object entidad);
    void SetKey(object entidad, long valor);
    bool KeyEsDefault(object entidad);
    BsonDocument ABson(object entidad);
}

/// <summary>
/// Acceso a una colección de MongoDB con una API parecida a DbSet de EF Core.
///
/// Las entidades que se leen con los métodos de este set quedan "seguidas" por el
/// GlamDbContext: si después se modifican y se llama a SaveChangesAsync(), los cambios
/// se guardan automáticamente (igual que con EF Core).
///
/// Para consultas de solo lectura (reportes) se puede usar <see cref="Collection"/> o
/// <see cref="AsQueryable"/> directamente: esos resultados NO quedan seguidos.
/// </summary>
public sealed class MongoSet<T> : IMongoSetInterno where T : class
{
    private readonly GlamDbContext _context;
    private readonly BsonMemberMap _idMap;

    public IMongoCollection<T> Collection { get; }
    public string NombreColeccion { get; }

    internal MongoSet(GlamDbContext context, IMongoDatabase database, string nombreColeccion)
    {
        _context = context;
        NombreColeccion = nombreColeccion;
        Collection = database.GetCollection<T>(nombreColeccion);
        ColeccionRaw = database.GetCollection<BsonDocument>(nombreColeccion);
        _idMap = BsonClassMap.LookupClassMap(typeof(T)).IdMemberMap
            ?? throw new InvalidOperationException($"La entidad {typeof(T).Name} no tiene Id.");
        UsaContador = _idMap.MemberType == typeof(int) || _idMap.MemberType == typeof(long);
    }

    // ─── Consultas (con seguimiento de cambios) ─────────────────

    /// <summary>Busca por clave primaria. Si la entidad ya está cargada en el contexto, la devuelve sin ir a la base.</summary>
    public async Task<T?> FindAsync(object id)
    {
        var enMemoria = _context.BuscarSeguida<T>(id);
        if (enMemoria != null) return enMemoria;

        var entidad = await Collection.Find(FiltroPorId(id)).FirstOrDefaultAsync();
        return entidad == null ? null : _context.Seguir(this, entidad);
    }

    public async Task<T?> FirstOrDefaultAsync(Expression<Func<T, bool>> filtro)
    {
        var entidad = await Collection.Find(filtro).FirstOrDefaultAsync();
        return entidad == null ? null : _context.Seguir(this, entidad);
    }

    public Task<List<T>> ToListAsync(
        Expression<Func<T, bool>>? filtro = null,
        Func<IFindFluent<T, T>, IFindFluent<T, T>>? opciones = null)
        => ToListAsync(filtro != null ? Builders<T>.Filter.Where(filtro) : Builders<T>.Filter.Empty, opciones);

    /// <summary>Todos los documentos, con orden/límite (ej: q => q.SortBy(c => c.Nombre)).</summary>
    public Task<List<T>> ToListAsync(Func<IFindFluent<T, T>, IFindFluent<T, T>> opciones)
        => ToListAsync(Builders<T>.Filter.Empty, opciones);

    public async Task<List<T>> ToListAsync(
        FilterDefinition<T> filtro,
        Func<IFindFluent<T, T>, IFindFluent<T, T>>? opciones = null)
    {
        var find = Collection.Find(filtro);
        if (opciones != null) find = opciones(find);
        var lista = await find.ToListAsync();
        return Seguir(lista);
    }

    public async Task<bool> AnyAsync(Expression<Func<T, bool>>? filtro = null)
    {
        var f = filtro != null ? Builders<T>.Filter.Where(filtro) : Builders<T>.Filter.Empty;
        return await Collection.Find(f).Limit(1).CountDocumentsAsync() > 0;
    }

    public async Task<int> CountAsync(Expression<Func<T, bool>>? filtro = null)
    {
        var f = filtro != null ? Builders<T>.Filter.Where(filtro) : Builders<T>.Filter.Empty;
        return (int)await Collection.CountDocumentsAsync(f);
    }

    /// <summary>Consulta LINQ de solo lectura (sin seguimiento de cambios).</summary>
    public IQueryable<T> AsQueryable() => Collection.AsQueryable();

    /// <summary>Registra en el contexto entidades leídas por fuera del set (para que se guarden sus cambios).</summary>
    public List<T> Seguir(IEnumerable<T> entidades) => entidades.Select(e => _context.Seguir(this, e)).ToList();

    // ─── Cambios (se aplican en SaveChangesAsync) ───────────────

    public void Add(T entidad) => _context.MarcarAgregada(this, entidad);

    public void AddRange(params T[] entidades) => AddRange((IEnumerable<T>)entidades);

    public void AddRange(IEnumerable<T> entidades)
    {
        foreach (var e in entidades) Add(e);
    }

    public void Update(T entidad) => _context.MarcarModificada(this, entidad);

    public void Remove(T entidad) => _context.MarcarEliminada(this, entidad);

    // ─── Helpers internos ───────────────────────────────────────

    internal static FilterDefinition<T> FiltroPorId(object id) =>
        new BsonDocumentFilterDefinition<T>(new BsonDocument("_id", BsonValue.Create(id)));

    Type IMongoSetInterno.Tipo => typeof(T);
    public IMongoCollection<BsonDocument> ColeccionRaw { get; }
    public bool UsaContador { get; }

    object? IMongoSetInterno.GetKey(object entidad) => _idMap.Getter(entidad);

    void IMongoSetInterno.SetKey(object entidad, long valor) =>
        _idMap.Setter(entidad, _idMap.MemberType == typeof(int) ? (object)checked((int)valor) : valor);

    bool IMongoSetInterno.KeyEsDefault(object entidad) => _idMap.Getter(entidad) switch
    {
        null => true,
        int i => i == 0,
        long l => l == 0,
        string s => string.IsNullOrEmpty(s),
        _ => false
    };

    BsonDocument IMongoSetInterno.ABson(object entidad) => ((T)entidad).ToBsonDocument();
}
