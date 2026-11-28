namespace Glam.Services.DTOs.Usuarios;

public class UsuarioListadoDto
{
    public int Id { get; set; }
    public string Nombre { get; set; } = null!;
    public string Apellido { get; set; } = null!;
    public string Email { get; set; } = null!;
    public string? Telefono { get; set; }
    public int TipoUsuarioId { get; set; }
    public string TipoUsuario { get; set; } = null!;

    /// <summary>Rol de acceso derivado del tipo: "admin" o "user".</summary>
    public string Rol => Glam.Data.Entities.Roles.DeTipoUsuario(TipoUsuarioId);
    public bool Activo { get; set; }
    public DateTime FechaCreacion { get; set; }
}

public class ActualizarUsuarioDto
{
    public string Nombre { get; set; } = null!;
    public string Apellido { get; set; } = null!;
    public string? DNI { get; set; }
    public string? Telefono { get; set; }
    public int TipoUsuarioId { get; set; }
}

/// <summary>DTO para que el usuario edite su propio perfil (nombre, apellido, DNI, teléfono).</summary>
public class ActualizarPerfilDto
{
    public string Nombre { get; set; } = null!;
    public string Apellido { get; set; } = null!;
    public string? DNI { get; set; }
    public string? Telefono { get; set; }
}

/// <summary>DTO para que el administrador cambie el rol de un usuario.</summary>
public class CambiarRolDto
{
    /// <summary>
    /// 1=Administrador, 2=Empleado, 3=Mayorista, 4=Minorista, 5=ClienteHabitual
    /// </summary>
    public int TipoUsuarioId { get; set; }
}

public class CambiarPasswordDto
{
    public string PasswordActual { get; set; } = null!;
    public string PasswordNuevo { get; set; } = null!;
}

public class DireccionEnvioDto
{
    public int Id { get; set; }
    public string Provincia { get; set; } = null!;
    public string Ciudad { get; set; } = null!;
    public string Calle { get; set; } = null!;
    public string? Piso { get; set; }
    public string CodigoPostal { get; set; } = null!;
    public bool EsPrincipal { get; set; }
}

public class CrearDireccionDto
{
    public string Provincia { get; set; } = null!;
    public string Ciudad { get; set; } = null!;
    public string Calle { get; set; } = null!;
    public string? Piso { get; set; }
    public string CodigoPostal { get; set; } = null!;
    public bool EsPrincipal { get; set; } = false;
}
