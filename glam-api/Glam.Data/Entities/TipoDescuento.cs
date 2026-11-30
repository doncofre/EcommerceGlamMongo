namespace Glam.Data.Entities;

/// <summary>
/// Tipos de descuento disponibles en el sistema.
/// Valores iniciales: 1=Global, 2=Por Categoría, 3=Por Tipo de Cliente, 5=Por Método de Pago (el 4 "Por Curso" se eliminó).
/// </summary>
public class TipoDescuento
{
    public int Id { get; set; }
    public string Descripcion { get; set; } = null!;

    // --- Propiedades de navegación ---
    public ICollection<Descuento> Descuentos { get; set; } = new List<Descuento>();
}
