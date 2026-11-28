using Glam.Data.Entities;

namespace Glam.Data.Repositories.Interfaces;

public interface IUsuarioRepository : IBaseRepository<Usuario>
{
    /// <summary>Busca un usuario por email. Usado para el proceso de login.</summary>
    Task<Usuario?> GetPorEmailAsync(string email);

    /// <summary>Obtiene el usuario con su tipo de usuario cargado.</summary>
    Task<Usuario?> GetByIdConTipoAsync(int id);

    /// <summary>Verifica si ya existe un usuario con ese email.</summary>
    Task<bool> ExisteEmailAsync(string email);
}
