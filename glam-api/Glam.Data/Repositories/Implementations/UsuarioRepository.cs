using Glam.Data.Context;
using Glam.Data.Entities;
using Glam.Data.Repositories.Interfaces;
using MongoDB.Driver;

namespace Glam.Data.Repositories.Implementations;

/// <summary>
/// Repositorio de usuarios.
/// Las búsquedas por email no distinguen mayúsculas (la colección usa collation "es", strength 2).
/// </summary>
public class UsuarioRepository : BaseRepository<Usuario>, IUsuarioRepository
{
    public UsuarioRepository(GlamDbContext context) : base(context, context.Usuarios) { }

    /// <summary>Todos los usuarios con su tipo de usuario.</summary>
    public override async Task<IEnumerable<Usuario>> GetAllAsync()
    {
        var usuarios = await _set.ToListAsync();
        var tipos = await Navegacion.TodosAsync(_context.TiposUsuario, t => t.Id);
        foreach (var u in usuarios)
            u.TipoUsuario = tipos.Buscar(u.TipoUsuarioId)!;
        return usuarios;
    }

    public async Task<Usuario?> GetPorEmailAsync(string email)
    {
        var usuario = await _set.FirstOrDefaultAsync(u => u.Email == email && u.Activo);
        return await ConTipoAsync(usuario);
    }

    public async Task<Usuario?> GetByIdConTipoAsync(int id)
    {
        return await ConTipoAsync(await _set.FindAsync(id));
    }

    public async Task<bool> ExisteEmailAsync(string email)
    {
        return await _set.AnyAsync(u => u.Email == email);
    }

    private async Task<Usuario?> ConTipoAsync(Usuario? usuario)
    {
        if (usuario != null)
            usuario.TipoUsuario = (await _context.TiposUsuario.FindAsync(usuario.TipoUsuarioId))!;
        return usuario;
    }
}
