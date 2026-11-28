namespace Glam.Data.Entities;

/// <summary>
/// Representa un usuario del sistema (admin, empleado, cliente registrado, etc.).
/// La contraseña se almacena como hash generado con BCrypt, nunca en texto plano.
/// </summary>
public class Usuario
{
    public int Id { get; set; }
    public int TipoUsuarioId { get; set; }
    public string Nombre { get; set; } = null!;
    public string Apellido { get; set; } = null!;
    public string? DNI { get; set; }

    /// <summary>Email único por usuario. Se usa también como nombre de usuario para el login.</summary>
    public string Email { get; set; } = null!;

    public string? Telefono { get; set; }

    /// <summary>Contraseña hasheada con BCrypt. Nunca almacenar la contraseña original.</summary>
    public string PasswordHash { get; set; } = null!;

    public bool Activo { get; set; } = true;
    public DateTime FechaCreacion { get; set; }
    public DateTime? UltimoAcceso { get; set; }

    // --- Confirmación de email ---
    /// <summary>true cuando el usuario verificó su email haciendo click en el link enviado.</summary>
    public bool EmailConfirmado { get; set; } = false;
    public string? TokenConfirmacion { get; set; }
    public DateTime? TokenConfirmacionExpira { get; set; }

    // --- Reset de contraseña ---
    public string? TokenResetPassword { get; set; }
    public DateTime? TokenResetPasswordExpira { get; set; }

    // --- Propiedades de navegación ---
    public TipoUsuario TipoUsuario { get; set; } = null!;
    public ICollection<DireccionEnvio> Direcciones { get; set; } = new List<DireccionEnvio>();
    public ICollection<Venta> Ventas { get; set; } = new List<Venta>();
    public ICollection<UsuarioCurso> Cursos { get; set; } = new List<UsuarioCurso>();

    /// <summary>Tokens de refresco activos del usuario para mantener la sesión.</summary>
    public ICollection<RefreshToken> RefreshTokens { get; set; } = new List<RefreshToken>();
}
