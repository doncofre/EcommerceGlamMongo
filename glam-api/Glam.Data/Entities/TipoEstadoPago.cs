namespace Glam.Data.Entities;

/// <summary>
/// Estados posibles de un pago.
/// Valores iniciales: 1=Pendiente, 2=Aprobado, 3=Rechazado, 4=Reembolsado.
/// </summary>
public class TipoEstadoPago
{
    public int Id { get; set; }
    public string Descripcion { get; set; } = null!;

    // --- Propiedades de navegación ---
    public ICollection<Pago> Pagos { get; set; } = new List<Pago>();
}
