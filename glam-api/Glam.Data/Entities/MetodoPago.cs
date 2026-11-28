namespace Glam.Data.Entities;

/// <summary>
/// Métodos de pago disponibles.
/// Valores iniciales: 1=Efectivo, 2=Tarjeta Débito, 3=Tarjeta Crédito,
/// 4=Mercado Pago, 5=Transferencia Bancaria.
/// </summary>
public class MetodoPago
{
    public int Id { get; set; }
    public string Descripcion { get; set; } = null!;

    /// <summary>
    /// Si es false, el método no aparece como opción en el checkout online.
    /// Las ventas locales (en el local) no se ven afectadas por este flag.
    /// </summary>
    public bool HabilitadoOnline { get; set; } = true;

    // --- Propiedades de navegación ---
    public ICollection<Pago> Pagos { get; set; } = new List<Pago>();
}
