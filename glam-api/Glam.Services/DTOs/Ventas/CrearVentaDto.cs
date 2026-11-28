namespace Glam.Services.DTOs.Ventas;

public class CrearVentaDto
{
    /// <summary>Id del usuario comprador. Null si es venta presencial anónima.</summary>
    public int? UsuarioId { get; set; }

    public bool EsVentaLocal { get; set; } = false;
    public string? CodigoCupon { get; set; }
    public string? Observaciones { get; set; }
    public int MetodoPagoId { get; set; }

    /// <summary>
    /// Descuento manual aplicado por el vendedor en el momento de la venta (0-100%).
    /// Si se especifica, reemplaza al descuento automático calculado (pero no al cupón).
    /// </summary>
    public decimal? DescuentoManual { get; set; }

    /// <summary>
    /// Dirección de envío seleccionada por el cliente.
    /// Null en ventas locales o cuando el cliente retira en persona.
    /// </summary>
    public int? DireccionEnvioId { get; set; }

    public List<ItemVentaDto> Items { get; set; } = new();
}

public class ItemVentaDto
{
    /// <summary>Producto del catálogo. Null = ítem libre (servicio, concepto no cargado).</summary>
    public int? ProductoId { get; set; }
    public int Cantidad { get; set; }

    /// <summary>Solo para ítems libres: descripción y precio unitario.</summary>
    public string? Descripcion { get; set; }
    public decimal? PrecioUnitario { get; set; }
}
