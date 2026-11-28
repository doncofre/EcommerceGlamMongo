namespace Glam.Data.Entities;

/// <summary>
/// Tabla clave-valor para guardar configuraciones del sistema.
/// Ejemplos: cuenta_bancaria_banco, cuenta_bancaria_cbu, etc.
/// </summary>
public class ConfiguracionSistema
{
    /// <summary>Clave única que identifica la configuración (PK).</summary>
    public string Clave { get; set; } = null!;

    /// <summary>Valor de la configuración (string, puede ser vacío).</summary>
    public string Valor { get; set; } = string.Empty;
}
