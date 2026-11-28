using System.Globalization;
using System.Text;

namespace Glam.Services.Helpers;

/// <summary>
/// Búsqueda por palabras: "esmalte semipermanente city girl" encuentra el producto
/// si CADA palabra aparece en algún campo (nombre, marca, variante, etc.).
/// Ignora mayúsculas y acentos.
/// </summary>
public static class BusquedaHelper
{
    /// <summary>Separa la búsqueda en palabras normalizadas.</summary>
    public static string[] ObtenerPalabras(string busqueda) =>
        Normalizar(busqueda).Split(' ', StringSplitOptions.RemoveEmptyEntries);

    /// <summary>True si todas las palabras aparecen en alguno de los campos.</summary>
    public static bool Coincide(string[] palabras, params string?[] campos)
    {
        var texto = Normalizar(string.Join(' ', campos.Where(c => !string.IsNullOrEmpty(c))));
        return palabras.All(p => texto.Contains(p));
    }

    /// <summary>Minúsculas y sin acentos ("Uñas Básicas" → "unas basicas").</summary>
    public static string Normalizar(string texto)
    {
        var descompuesto = texto.ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(descompuesto.Length);
        foreach (var c in descompuesto)
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                sb.Append(c);
        return sb.ToString().Normalize(NormalizationForm.FormC);
    }
}
