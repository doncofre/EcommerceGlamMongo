using Glam.Data.Entities;

namespace Glam.Data.Repositories.Interfaces;

public interface IRefreshTokenRepository
{
    /// <summary>Guarda un nuevo refresh token en la base de datos.</summary>
    Task AddAsync(RefreshToken token);

    /// <summary>Busca un refresh token por su valor. Devuelve null si no existe.</summary>
    Task<RefreshToken?> GetPorTokenAsync(string token);

    /// <summary>Revoca todos los refresh tokens activos de un usuario (al cerrar sesión).</summary>
    Task RevocarTodosDeUsuarioAsync(int usuarioId);
}
