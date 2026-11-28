namespace Glam.Data.Entities;

/// <summary>
/// Estados posibles de un envío.
/// Valores iniciales: 1=Preparando, 2=Despachado, 3=Entregado, 4=Cancelado.
/// </summary>
public class TipoEstadoEnvio
{
    public int Id { get; set; }
    public string Descripcion { get; set; } = null!;

    // --- Propiedades de navegación ---
    public ICollection<Envio> Envios { get; set; } = new List<Envio>();
}
