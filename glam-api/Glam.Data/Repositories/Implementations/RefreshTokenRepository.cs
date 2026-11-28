using Glam.Data.Context;
using Glam.Data.Entities;
using Glam.Data.Repositories.Interfaces;
using MongoDB.Driver;

namespace Glam.Data.Repositories.Implementations;

public class RefreshTokenRepository : IRefreshTokenRepository
{
    private readonly GlamDbContext _context;

    public RefreshTokenRepository(GlamDbContext context)
    {
        _context = context;
    }

    public Task AddAsync(RefreshToken token)
    {
        _context.RefreshTokens.Add(token);
        return Task.CompletedTask;
    }

    /// <summary>Busca el refresh token con su usuario y el tipo de usuario (para regenerar el JWT).</summary>
    public async Task<RefreshToken?> GetPorTokenAsync(string token)
    {
        var refreshToken = await _context.RefreshTokens.FirstOrDefaultAsync(rt => rt.Token == token);
        if (refreshToken == null) return null;

        var usuario = (await _context.Usuarios.FindAsync(refreshToken.UsuarioId))!;
        usuario.TipoUsuario = (await _context.TiposUsuario.FindAsync(usuario.TipoUsuarioId))!;
        refreshToken.Usuario = usuario;
        return refreshToken;
    }

    public async Task RevocarTodosDeUsuarioAsync(int usuarioId)
    {
        var tokens = await _context.RefreshTokens.ToListAsync(rt => rt.UsuarioId == usuarioId && !rt.Revocado);

        // Los cambios se guardan en el próximo SaveChangesAsync()
        foreach (var token in tokens)
        {
            token.Revocado = true;
        }
    }
}
