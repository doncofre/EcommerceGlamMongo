namespace Glam.Data.Entities;

/// <summary>
/// Representa una compra de mercadería a un proveedor.
/// Puede cargarse manualmente desde la interfaz o mediante importación de CSV.
/// Al confirmar una compra, el stock de los productos involucrados se actualiza automáticamente.
/// </summary>
public class Compra
{
    public int Id { get; set; }
    public int? ProveedorId { get; set; }
    public DateTime FechaCompra { get; set; }
    public decimal? Total { get; set; }

    /// <summary>Indica cómo se cargó: "Manual" o "CSV".</summary>
    public string? OrigenCarga { get; set; }

    /// <summary>Usuario que registró esta compra en el sistema.</summary>
    public int UsuarioRegistroId { get; set; }

    public string? Observaciones { get; set; }

    // --- Propiedades de navegación ---
    public Proveedor? Proveedor { get; set; }
    public Usuario UsuarioRegistro { get; set; } = null!;
    public ICollection<DetalleCompra> Detalles { get; set; } = new List<DetalleCompra>();
}
