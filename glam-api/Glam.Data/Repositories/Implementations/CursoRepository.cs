using Glam.Data.Context;
using Glam.Data.Entities;
using Glam.Data.Repositories.Interfaces;
using MongoDB.Driver;

namespace Glam.Data.Repositories.Implementations;

/// <summary>
/// Repositorio de cursos. Los videos de cada curso se guardan embebidos en el documento del curso.
/// </summary>
public class CursoRepository : BaseRepository<Curso>, ICursoRepository
{
    public CursoRepository(GlamDbContext context) : base(context, context.Cursos) { }

    public async Task<Curso?> GetByIdConVideosAsync(int id)
    {
        var curso = await _set.FindAsync(id);
        if (curso != null) OrdenarVideos(curso);
        return curso;
    }

    public async Task<bool> UsuarioTieneAccesoAsync(int usuarioId, int cursoId)
    {
        return await _context.UsuariosCurso.AnyAsync(uc => uc.UsuarioId == usuarioId && uc.CursoId == cursoId);
    }

    public async Task<IEnumerable<Curso>> GetCursosDeUsuarioAsync(int usuarioId)
    {
        var accesos = await _context.UsuariosCurso.ToListAsync(uc => uc.UsuarioId == usuarioId);
        var cursoIds = accesos.Select(uc => uc.CursoId).ToList();
        var cursos = (await _set.ToListAsync(Builders<Curso>.Filter.In(c => c.Id, cursoIds)))
            .ToDictionary(c => c.Id);

        // Mismo orden que los accesos del usuario
        return accesos
            .Where(uc => cursos.ContainsKey(uc.CursoId))
            .Select(uc => OrdenarVideos(cursos[uc.CursoId]))
            .ToList();
    }

    private static Curso OrdenarVideos(Curso curso)
    {
        curso.Videos = curso.Videos.OrderBy(v => v.Orden).ToList();
        return curso;
    }
}
