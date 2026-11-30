namespace Glam.API.Swagger;

// =============================================
// MODELOS DE RESPUESTA PARA LA DOCUMENTACIÓN
// Varios endpoints devuelven objetos anónimos (new { ... }).
// Estas clases describen esa misma forma para que Swagger muestre el esquema.
// =============================================

/// <summary>Respuesta de error estándar (400, 401, 403, 404, 500).</summary>
public class ErrorResponse
{
    /// <summary>Siempre false en las respuestas de error.</summary>
    /// <example>false</example>
    public bool Exito { get; set; }

    /// <summary>Mensaje legible para mostrar al usuario.</summary>
    /// <example>No se encontró el recurso solicitado.</example>
    public string Mensaje { get; set; } = string.Empty;

    /// <summary>Solo en errores de validación (400): mensajes por campo.</summary>
    public Dictionary<string, string[]>? Errores { get; set; }
}

/// <summary>Respuesta simple con un mensaje de confirmación.</summary>
public class MensajeResponse
{
    /// <example>Operación realizada correctamente.</example>
    public string Mensaje { get; set; } = string.Empty;
}

/// <summary>Página de resultados.</summary>
public class PaginaResponse<T>
{
    /// <summary>Elementos de la página actual.</summary>
    public List<T> Items { get; set; } = new();
    /// <summary>Total de elementos (todas las páginas).</summary>
    /// <example>57</example>
    public int TotalItems { get; set; }
    /// <summary>Número de página actual (empieza en 1).</summary>
    /// <example>1</example>
    public int Pagina { get; set; }
    /// <summary>Elementos por página.</summary>
    /// <example>25</example>
    public int PorPagina { get; set; }
    /// <summary>Cantidad total de páginas.</summary>
    /// <example>3</example>
    public int TotalPaginas { get; set; }
}

/// <summary>Página de resultados de ?page=&limit=. Incluye los alias en inglés page / limit / total / totalPages.</summary>
public class PaginaApiResponse<T> : PaginaResponse<T>
{
    /// <example>1</example>
    public int Page { get; set; }
    /// <example>12</example>
    public int Limit { get; set; }
    /// <example>57</example>
    public int Total { get; set; }
    /// <example>5</example>
    public int TotalPages { get; set; }
}

/// <summary>Respuesta del registro de usuario.</summary>
public class RegistroResponse<TUsuario>
{
    /// <example>Cuenta creada. Revisá tu email para confirmarla antes de iniciar sesión.</example>
    public string Mensaje { get; set; } = string.Empty;
    /// <summary>Datos del usuario creado.</summary>
    public TUsuario? Usuario { get; set; }
}

/// <summary>Configuración pública del login con Google.</summary>
public class GoogleConfigResponse
{
    /// <summary>Client ID de OAuth. Vacío = login con Google deshabilitado.</summary>
    /// <example>1023288453673-xxxx.apps.googleusercontent.com</example>
    public string ClientId { get; set; } = string.Empty;
}

/// <summary>URL de una imagen subida.</summary>
public class ImagenResponse
{
    /// <example>/imagenes/productos/3f2b1c9e-8d7a-4a4e-9b1f-2c3d4e5f6a7b.jpg</example>
    public string Url { get; set; } = string.Empty;
}

/// <summary>Datos de la cuenta bancaria para pagos por transferencia.</summary>
public class CuentaBancariaResponse
{
    /// <example>Banco Nación</example>
    public string Banco { get; set; } = string.Empty;
    /// <example>Glam Rosario</example>
    public string Titular { get; set; } = string.Empty;
    /// <example>0110000000000000000000</example>
    public string Cbu { get; set; } = string.Empty;
    /// <example>glam.rosario</example>
    public string Alias { get; set; } = string.Empty;
    /// <example>20-12345678-9</example>
    public string Cuit { get; set; } = string.Empty;
}

/// <summary>Método de pago disponible en el checkout.</summary>
public class MetodoPagoResponse
{
    /// <example>3</example>
    public int Id { get; set; }
    /// <example>Mercado Pago</example>
    public string Descripcion { get; set; } = string.Empty;
}

/// <summary>Método de pago con su estado (vista admin).</summary>
public class MetodoPagoAdminResponse : MetodoPagoResponse
{
    /// <summary>Si aparece en el checkout online.</summary>
    /// <example>true</example>
    public bool HabilitadoOnline { get; set; }
}

/// <summary>Preferencia de pago creada en Mercado Pago.</summary>
public class PreferenciaMercadoPagoResponse
{
    /// <summary>URL a la que se redirige al cliente para pagar.</summary>
    public string UrlPago { get; set; } = string.Empty;
    /// <summary>Id de la preferencia en Mercado Pago.</summary>
    public string PreferenciaId { get; set; } = string.Empty;
}

/// <summary>Resultado de un pago de Mercado Pago ya registrado en la venta.</summary>
public class ResultadoPagoResponse
{
    /// <example>125</example>
    public int VentaId { get; set; }
    /// <summary>approved, pending o rejected.</summary>
    /// <example>approved</example>
    public string Estado { get; set; } = string.Empty;
}

/// <summary>Punto de la serie de ventas por período.</summary>
public class VentasPorPeriodoResponse
{
    /// <example>2026-11-01</example>
    public string Fecha { get; set; } = string.Empty;
    /// <example>42</example>
    public int TotalVentas { get; set; }
    /// <example>358500.00</example>
    public decimal MontoTotal { get; set; }
}
