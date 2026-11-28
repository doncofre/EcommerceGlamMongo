namespace Glam.Data.Entities;

/// <summary>
/// Representa un proveedor de productos para el negocio.
/// </summary>
public class Proveedor
{
    public int Id { get; set; }
    public string Nombre { get; set; } = null!;
    public string? Telefono { get; set; }
    public string? Email { get; set; }
    public bool Activo { get; set; } = true;

    // --- Propiedades de navegación ---
    public ICollection<Producto> Productos { get; set; } = new List<Producto>();
    public ICollection<Compra> Compras { get; set; } = new List<Compra>();
}
