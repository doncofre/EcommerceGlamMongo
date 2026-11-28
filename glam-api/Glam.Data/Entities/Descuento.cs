namespace Glam.Data.Entities;

/// <summary>
/// Representa una regla de descuento configurable.
/// Puede aplicar de forma global, por categoría, por tipo de cliente o por curso.
///
/// Regla de negocio: se aplica el MAYOR descuento disponible (no se acumulan).
/// El único que se suma aparte es el cupón de descuento.
/// </summary>
public class Descuento
{
    public int Id { get; set; }
    public string Descripcion { get; set; } = null!;

    /// <summary>Porcentaje de descuento (ej: 20 = 20%).</summary>
    public decimal Porcentaje { get; set; }

    public int TipoDescuentoId { get; set; }

    /// <summary>Completar solo si TipoDescuento = "Por Categoría".</summary>
    public int? CategoriaId { get; set; }

    /// <summary>Completar solo si TipoDescuento = "Por Tipo de Cliente".</summary>
    public int? TipoUsuarioId { get; set; }

    /// <summary>Completar solo si TipoDescuento = "Por Curso".</summary>
    public int? CursoId { get; set; }

    /// <summary>Completar solo si TipoDescuento = "Por Método de Pago" (ej: 10% pagando con débito).</summary>
    public int? MetodoPagoId { get; set; }

    public DateTime? FechaInicio { get; set; }

    /// <summary>Si es null, el descuento no tiene vencimiento.</summary>
    public DateTime? FechaFin { get; set; }

    public bool Activo { get; set; } = true;

    // --- Propiedades de navegación ---
    public TipoDescuento TipoDescuento { get; set; } = null!;
    public Categoria? Categoria { get; set; }
    public TipoUsuario? TipoUsuario { get; set; }
    public Curso? Curso { get; set; }
    public MetodoPago? MetodoPago { get; set; }
}
