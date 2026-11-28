namespace Glam.Services.DTOs.Auth;

public class LoginResponseDto
{
    public string Token { get; set; } = null!;
    public string RefreshToken { get; set; } = null!;
    public DateTime Expiracion { get; set; }
    public UsuarioResponseDto Usuario { get; set; } = null!;
}
