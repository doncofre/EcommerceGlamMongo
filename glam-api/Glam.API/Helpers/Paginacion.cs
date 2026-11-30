using Glam.API.Swagger;

namespace Glam.API.Helpers;

/// <summary>
/// Paginación estándar en memoria para los listados (?page=&amp;limit=).
/// Devuelve la misma forma que el listado de productos.
/// </summary>
public static class Paginacion
{
    public const int LimiteMaximo = 100;

    /// <summary>Valida page y limit. Devuelve el mensaje de error o null si son válidos.</summary>
    public static string? Validar(int page, int limit)
    {
        if (page < 1) return "El parámetro page debe ser mayor o igual a 1.";
        if (limit < 1 || limit > LimiteMaximo) return $"El parámetro limit debe estar entre 1 y {LimiteMaximo}.";
        return null;
    }

    /// <summary>Arma la página pedida a partir de la lista completa.</summary>
    public static PaginaApiResponse<T> Paginar<T>(IEnumerable<T> origen, int page, int limit)
    {
        var lista = origen as IList<T> ?? origen.ToList();
        var total = lista.Count;
        var totalPaginas = (int)Math.Ceiling(total / (double)limit);

        return new PaginaApiResponse<T>
        {
            Items = lista.Skip((page - 1) * limit).Take(limit).ToList(),
            TotalItems = total,
            Pagina = page,
            PorPagina = limit,
            TotalPaginas = totalPaginas,
            Page = page,
            Limit = limit,
            Total = total,
            TotalPages = totalPaginas
        };
    }
}
