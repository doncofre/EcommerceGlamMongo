namespace Glam.Data.Entities;

/// <summary>
/// Representa un cupón de descuento con código único.
/// Los cupones son el ÚNICO tipo de descuento que se SUMA al descuento principal.
/// Ejemplo: 30% (descuento mayor) + 5% (cupón) = 35% total.
/// </summary>
public class Cupon
{
    public int Id { get; set; }

    /// <summary>Código que el cliente ingresa para aplicar el cupón. Debe ser único.</summary>
    public string Codigo { get; set; } = null!;

    /// <summary>Porcentaje de descuento adicional (ej: 5 = 5%).</summary>
    public decimal Porcentaje { get; set; }

    /// <summary>Cantidad máxima de veces que se puede usar. Null = ilimitado.</summary>
    public int? UsoMaximo { get; set; }

    /// <summary>Contador de cuántas veces fue usado hasta ahora.</summary>
    public int UsoActual { get; set; } = 0;

    public DateTime? FechaInicio { get; set; }
    public DateTime? FechaFin { get; set; }
    public bool Activo { get; set; } = true;

    // --- Propiedades de navegación ---
    public ICollection<Venta> Ventas { get; set; } = new List<Venta>();
}
