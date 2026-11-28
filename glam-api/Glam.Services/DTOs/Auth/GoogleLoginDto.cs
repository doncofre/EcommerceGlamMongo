namespace Glam.Services.DTOs.Auth;

/// <summary>ID token ("credential") que devuelve el botón de Google en el front.</summary>
public class GoogleLoginDto
{
    public string Credential { get; set; } = string.Empty;
}
