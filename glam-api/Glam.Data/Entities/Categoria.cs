namespace Glam.Data.Entities;

/// <summary>
/// Representa una categoría de productos.
/// Soporta categorías anidadas mediante la referencia a CategoriaPadreId.
/// Ejemplo: Uñas (padre) -> Esmaltes (hijo) -> Semipermanentes (nieto)
/// </summary>
public class Categoria
{
    public int Id { get; set; }
    public string Nombre { get; set; } = null!;

    /// <summary>Descripción interna, de uso administrativo (no se muestra en la tienda).</summary>
    public string? Descripcion { get; set; }

    /// <summary>
    /// Si es null, es una categoría raíz (no tiene padre).
    /// </summary>
    public int? CategoriaPadreId { get; set; }

    public bool Activo { get; set; } = true;

    // --- Propiedades de navegación (relaciones) ---

    /// <summary>Categoría padre, si existe.</summary>
    public Categoria? CategoriaPadre { get; set; }

    /// <summary>Subcategorías que dependen de esta categoría.</summary>
    public ICollection<Categoria> Subcategorias { get; set; } = new List<Categoria>();

    public ICollection<Producto> Productos { get; set; } = new List<Producto>();
    public ICollection<Descuento> Descuentos { get; set; } = new List<Descuento>();
}
