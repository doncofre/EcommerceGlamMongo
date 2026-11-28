namespace Glam.Services.DTOs.Auth;

public class UsuarioResponseDto
{
    public int Id { get; set; }
    public string Nombre { get; set; } = null!;
    public string Apellido { get; set; } = null!;
    public string Email { get; set; } = null!;
    public string? DNI { get; set; }
    public string? Telefono { get; set; }
    public int TipoUsuarioId { get; set; }
    public string TipoUsuario { get; set; } = null!;

    /// <summary>Rol de acceso: "admin" o "user".</summary>
    public string Rol { get; set; } = Glam.Data.Entities.Roles.User;
    public bool Activo { get; set; }
    public DateTime FechaCreacion { get; set; }
}
