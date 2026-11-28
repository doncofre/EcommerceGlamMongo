namespace Glam.Data.Entities;

/// <summary>
/// Tipos de usuario del sistema.
/// Valores iniciales: 1=Administrador, 2=Empleado, 3=Mayorista, 4=Minorista, 5=Cliente Habitual.
/// Se cargan como datos semilla (seed data) en el DbContext.
/// </summary>
public class TipoUsuario
{
    public int Id { get; set; }
    public string Descripcion { get; set; } = null!;

    // --- Propiedades de navegación ---
    public ICollection<Usuario> Usuarios { get; set; } = new List<Usuario>();
    public ICollection<Descuento> Descuentos { get; set; } = new List<Descuento>();
}

/// <summary>
/// Roles de acceso del sistema (lo que pide la consigna: "user" y "admin").
/// El TipoUsuario sigue existiendo como categoría comercial (precios mayoristas, descuentos);
/// el rol define los permisos:
///   - admin → Administrador (1) y Empleado (2): acceden al panel de administración.
///   - user  → Mayorista, Minorista, Cliente Habitual: rol por defecto al registrarse.
/// </summary>
public static class Roles
{
    public const string Admin = "admin";
    public const string User  = "user";

    /// <summary>Tipo de usuario que se asigna al registrarse (Minorista → rol "user").</summary>
    public const int TipoUsuarioPorDefecto = 4;

    public static string DeTipoUsuario(int tipoUsuarioId) =>
        tipoUsuarioId is 1 or 2 ? Admin : User;
}
