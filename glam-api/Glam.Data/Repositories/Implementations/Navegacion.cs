using Glam.Data.Context;
using MongoDB.Driver;

namespace Glam.Data.Repositories.Implementations;

/// <summary>
/// Carga de relaciones entre colecciones (reemplaza a .Include() de EF Core).
///
/// En MongoDB cada entidad vive en su colección y se relaciona por Id, así que para
/// completar una propiedad de navegación (ej: venta.Usuario) se buscan todos los Ids
/// necesarios en UNA sola consulta ($in) y se asignan en memoria. Esto evita el
/// problema N+1 (una consulta por cada fila).
/// </summary>
internal static class Navegacion
{
    /// <summary>Busca las entidades cuyos Ids aparecen en <paramref name="ids"/> y las devuelve indexadas por Id.</summary>
    public static async Task<Dictionary<int, T>> PorIdsAsync<T>(
        MongoSet<T> set, IEnumerable<int?> ids, Func<T, int> id) where T : class
    {
        var lista = ids.Where(i => i.HasValue).Select(i => i!.Value).Distinct().ToList();
        if (lista.Count == 0) return new Dictionary<int, T>();

        var filtro = Builders<T>.Filter.In("_id", lista);
        var entidades = await set.ToListAsync(filtro);
        return entidades.ToDictionary(id);
    }

    public static Task<Dictionary<int, T>> PorIdsAsync<T>(
        MongoSet<T> set, IEnumerable<int> ids, Func<T, int> id) where T : class
        => PorIdsAsync(set, ids.Select(i => (int?)i), id);

    /// <summary>Carga una tabla de referencia completa (tipos, estados, métodos de pago: pocas filas).</summary>
    public static async Task<Dictionary<int, T>> TodosAsync<T>(MongoSet<T> set, Func<T, int> id) where T : class
        => (await set.ToListAsync()).ToDictionary(id);

    public static T? Buscar<T>(this Dictionary<int, T> dic, int? id) where T : class
        => id.HasValue && dic.TryGetValue(id.Value, out var e) ? e : null;
}
