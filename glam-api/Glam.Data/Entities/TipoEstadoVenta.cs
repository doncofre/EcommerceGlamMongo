namespace Glam.Data.Entities;

/// <summary>
/// Estados posibles de una venta.
/// Valores iniciales: 1=Pendiente, 2=Completada, 3=Cancelada, 4=Reembolsada.
/// </summary>
public class TipoEstadoVenta
{
    public int Id { get; set; }
    public string Descripcion { get; set; } = null!;

    // --- Propiedades de navegación ---
    public ICollection<Venta> Ventas { get; set; } = new List<Venta>();
}
