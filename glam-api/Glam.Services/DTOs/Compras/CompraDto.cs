namespace Glam.Services.DTOs.Compras;

public class CompraListadoDto
{
    public int Id { get; set; }
    public string? ProveedorNombre { get; set; }
    public DateTime FechaCompra { get; set; }
    public decimal Total { get; set; }
    public int CantidadProductos { get; set; }
    public string? OrigenCarga { get; set; }
    public string UsuarioRegistro { get; set; } = null!;
}

public class CompraDetalleDto : CompraListadoDto
{
    public string? Observaciones { get; set; }
    public List<DetalleCompraDto> Detalles { get; set; } = new();
}

public class DetalleCompraDto
{
    public int ProductoId { get; set; }
    public string? NombreProducto { get; set; }
    public int Cantidad { get; set; }
    public decimal PrecioUnitario { get; set; }
    public decimal Subtotal { get; set; }
}

public class CrearCompraDto
{
    public int? ProveedorId { get; set; }
    public DateTime FechaCompra { get; set; }
    public string? Observaciones { get; set; }
    public List<CrearDetalleCompraDto> Detalles { get; set; } = new();
}

public class CrearDetalleCompraDto
{
    public int ProductoId { get; set; }
    public int Cantidad { get; set; }
    public decimal PrecioUnitario { get; set; }
}

/// <summary>Resultado previo de procesar un CSV, para mostrar al usuario antes de confirmar.</summary>
public class ResultadoImportacionDto
{
    public string TokenImportacion { get; set; } = null!; // Token temporal para confirmar
    public List<ItemImportacionDto> ProductosActualizados { get; set; } = new();
    public List<ItemImportacionDto> ProductosNuevos { get; set; } = new();
    public List<string> Errores { get; set; } = new();
}

public class ItemImportacionDto
{
    public int? ProductoId { get; set; }
    public string? Nombre { get; set; }
    public int Cantidad { get; set; }
    public decimal PrecioUnitario { get; set; }
}

public class ConfirmarImportacionDto
{
    public string TokenImportacion { get; set; } = null!;
    public int? ProveedorId { get; set; }
    public DateTime FechaCompra { get; set; }
    public string? Observaciones { get; set; }
}
