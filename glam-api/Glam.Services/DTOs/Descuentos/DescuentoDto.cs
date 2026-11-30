using System.ComponentModel.DataAnnotations;

namespace Glam.Services.DTOs.Descuentos;

public class DescuentoDto
{
    public int Id { get; set; }
    public string Descripcion { get; set; } = null!;
    public decimal Porcentaje { get; set; }
    public int TipoDescuentoId { get; set; }
    public string TipoDescuento { get; set; } = null!;
    public int? CategoriaId { get; set; }
    public string? Categoria { get; set; }
    public int? TipoUsuarioId { get; set; }
    public string? TipoUsuario { get; set; }
    public string? MetodoPago { get; set; }
    public int? MetodoPagoId { get; set; }
    public DateTime? FechaInicio { get; set; }
    public DateTime? FechaFin { get; set; }
    public bool Activo { get; set; }
}

public class CrearDescuentoDto
{
    [Required(ErrorMessage = "La descripción es obligatoria.")]
    [StringLength(200, MinimumLength = 3, ErrorMessage = "La descripción debe tener entre 3 y 200 caracteres.")]
    public string Descripcion { get; set; } = null!;
    [Range(0.01, 100, ErrorMessage = "El porcentaje debe estar entre 0,01 y 100.")]
    public decimal Porcentaje { get; set; }
    [Range(1, int.MaxValue, ErrorMessage = "El tipo de descuento es obligatorio.")]
    public int TipoDescuentoId { get; set; }
    public int? CategoriaId { get; set; }
    public int? TipoUsuarioId { get; set; }
    public int? MetodoPagoId { get; set; }
    public DateTime? FechaInicio { get; set; }
    public DateTime? FechaFin { get; set; }
}

public class CuponDto
{
    public int Id { get; set; }
    public string Codigo { get; set; } = null!;
    public decimal Porcentaje { get; set; }
    public int? UsoMaximo { get; set; }
    public int UsoActual { get; set; }
    public DateTime? FechaFin { get; set; }
    public bool Activo { get; set; }
}

public class CrearCuponDto
{
    [Required(ErrorMessage = "El código del cupón es obligatorio.")]
    [StringLength(50, MinimumLength = 3, ErrorMessage = "El código debe tener entre 3 y 50 caracteres.")]
    public string Codigo { get; set; } = null!;
    [Range(0.01, 100, ErrorMessage = "El porcentaje debe estar entre 0,01 y 100.")]
    public decimal Porcentaje { get; set; }
    [Range(1, int.MaxValue, ErrorMessage = "El uso máximo debe ser al menos 1.")]
    public int? UsoMaximo { get; set; }
    public DateTime? FechaInicio { get; set; }
    public DateTime? FechaFin { get; set; }
}

public class CalcularDescuentoDto
{
    /// <summary>ID del usuario autenticado (para buscar su tipo automáticamente).</summary>
    public int? UsuarioId { get; set; }

    /// <summary>
    /// Tipo de usuario directo (alternativa a UsuarioId).
    /// Si se provee, no hace falta buscar el usuario en la DB.
    /// Útil cuando el frontend ya conoce el tipo (ej: en venta presencial sin cliente asociado).
    /// </summary>
    public int? TipoUsuarioId { get; set; }

    public int? CategoriaId { get; set; }
    public int? MetodoPagoId { get; set; }
    public string? CodigoCupon { get; set; }
    public decimal MontoBase { get; set; }
}

public class ResultadoDescuentoDto
{
    public decimal PorcentajeDescuentoPrincipal { get; set; }
    public string? OrigenDescuento { get; set; }
    public decimal PorcentajeCupon { get; set; }
    public string? CodigoCupon { get; set; }
    public decimal PorcentajeTotal { get; set; }
    public decimal MontoFinal { get; set; }
}
