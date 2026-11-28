namespace Glam.Data.Entities;

/// <summary>
/// Registro de auditoría para rastrear acciones importantes del sistema.
/// Útil para detectar irregularidades: modificaciones de precios, cancelaciones, cambios de stock, etc.
/// Usa bigint (long) para el Id porque puede crecer mucho con el tiempo.
/// </summary>
public class AuditLog
{
    public long Id { get; set; }

    /// <summary>Usuario que realizó la acción. Null si fue una acción automática del sistema.</summary>
    public int? UsuarioId { get; set; }

    /// <summary>Nombre de la acción realizada. Ej: "ModificoPrecio", "CanceloVenta", "AjusteStock".</summary>
    public string Accion { get; set; } = null!;

    /// <summary>Nombre de la entidad afectada. Ej: "Producto", "Venta", "Usuario".</summary>
    public string Entidad { get; set; } = null!;

    /// <summary>Id del registro afectado.</summary>
    public int? EntidadId { get; set; }

    /// <summary>Estado del registro antes del cambio, serializado como JSON.</summary>
    public string? ValorAnterior { get; set; }

    /// <summary>Estado del registro después del cambio, serializado como JSON.</summary>
    public string? ValorNuevo { get; set; }

    public DateTime Fecha { get; set; }

    /// <summary>Dirección IP desde donde se realizó la acción.</summary>
    public string? IP { get; set; }

    // --- Propiedades de navegación ---
    public Usuario? Usuario { get; set; }
}
