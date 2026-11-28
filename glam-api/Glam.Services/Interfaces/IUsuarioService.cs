using Glam.Services.DTOs.Auth;
using Glam.Services.DTOs.Usuarios;

namespace Glam.Services.Interfaces;

public interface IUsuarioService
{
    Task<IEnumerable<UsuarioListadoDto>> GetTodosAsync();
    Task<UsuarioResponseDto?> GetByIdAsync(int id);
    Task<UsuarioResponseDto> ActualizarAsync(int id, ActualizarUsuarioDto dto, int usuarioIdSolicitante);
    Task<UsuarioResponseDto> ActualizarPerfilAsync(int id, ActualizarPerfilDto dto);
    Task CambiarPasswordAsync(int id, CambiarPasswordDto dto);
    Task<UsuarioListadoDto> CambiarRolAsync(int id, int nuevoTipoUsuarioId, int adminId);
    Task DesactivarAsync(int id, int usuarioIdSolicitante);

    // Direcciones de envío
    Task<IEnumerable<DireccionEnvioDto>> GetDireccionesAsync(int usuarioId);
    Task<DireccionEnvioDto> AgregarDireccionAsync(int usuarioId, CrearDireccionDto dto);
    Task<DireccionEnvioDto> ActualizarDireccionAsync(int direccionId, CrearDireccionDto dto);
    Task EliminarDireccionAsync(int direccionId, int usuarioId);
    Task SetDireccionPrincipalAsync(int direccionId, int usuarioId);
}
