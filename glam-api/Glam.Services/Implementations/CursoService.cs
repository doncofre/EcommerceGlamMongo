using Glam.Data.Entities;
using Glam.Data.Repositories.Interfaces;
using Glam.Services.DTOs.Cursos;
using Glam.Services.Exceptions;
using Glam.Services.Interfaces;

namespace Glam.Services.Implementations;

public class CursoService : ICursoService
{
    private readonly IUnitOfWork _unitOfWork;

    public CursoService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<IEnumerable<CursoPublicoDto>> GetTodosPublicoAsync()
    {
        var cursos = await _unitOfWork.Cursos.GetAllAsync();
        return cursos.Where(c => c.Activo).Select(c => new CursoPublicoDto
        {
            Id = c.Id,
            Nombre = c.Nombre,
            Descripcion = c.Descripcion,
            Precio = c.Precio,
            ImagenUrl = c.ImagenUrl,
            CantidadVideos = c.Videos.Count
        });
    }

    public async Task<IEnumerable<CursoDetalleDto>> GetTodosAdminAsync()
    {
        var cursos = await _unitOfWork.Cursos.GetAllAsync();
        return cursos.Select(c => new CursoDetalleDto
        {
            Id = c.Id,
            Nombre = c.Nombre,
            Descripcion = c.Descripcion,
            Precio = c.Precio,
            ImagenUrl = c.ImagenUrl,
            CantidadVideos = c.Videos.Count,
            TieneAcceso = true, // No aplica para admin
            Videos = c.Videos.Select(v => new VideoDto
            {
                Id = v.Id,
                Titulo = v.Titulo,
                Descripcion = v.Descripcion,
                Orden = v.Orden,
                DuracionMinutos = v.DuracionMinutos,
                VideoUrl = v.VideoUrl
            }).ToList()
        });
    }

    public async Task<CursoDetalleDto?> GetByIdAsync(int id, int? usuarioId)
    {
        var curso = await _unitOfWork.Cursos.GetByIdConVideosAsync(id);
        if (curso == null) return null;

        // Verificar si el usuario tiene acceso a los videos
        var tieneAcceso = usuarioId.HasValue &&
            await _unitOfWork.Cursos.UsuarioTieneAccesoAsync(usuarioId.Value, id);

        return new CursoDetalleDto
        {
            Id = curso.Id,
            Nombre = curso.Nombre,
            Descripcion = curso.Descripcion,
            Precio = curso.Precio,
            ImagenUrl = curso.ImagenUrl,
            CantidadVideos = curso.Videos.Count,
            TieneAcceso = tieneAcceso,
            Videos = curso.Videos.Select(v => new VideoDto
            {
                Id = v.Id,
                Titulo = v.Titulo,
                Descripcion = v.Descripcion,
                Orden = v.Orden,
                DuracionMinutos = v.DuracionMinutos,
                // Solo devolver la URL si el usuario tiene acceso
                VideoUrl = tieneAcceso ? v.VideoUrl : null
            }).ToList()
        };
    }

    public async Task<IEnumerable<CursoDetalleDto>> GetCursosDeUsuarioAsync(int usuarioId)
    {
        var cursos = await _unitOfWork.Cursos.GetCursosDeUsuarioAsync(usuarioId);
        return cursos.Select(c => new CursoDetalleDto
        {
            Id = c.Id,
            Nombre = c.Nombre,
            Descripcion = c.Descripcion,
            Precio = c.Precio,
            ImagenUrl = c.ImagenUrl,
            CantidadVideos = c.Videos.Count,
            TieneAcceso = true, // Si está en esta lista, tiene acceso
            Videos = c.Videos.Select(v => new VideoDto
            {
                Id = v.Id,
                Titulo = v.Titulo,
                Descripcion = v.Descripcion,
                Orden = v.Orden,
                DuracionMinutos = v.DuracionMinutos,
                VideoUrl = v.VideoUrl
            }).ToList()
        });
    }

    public async Task<CursoDetalleDto> CrearAsync(CrearCursoDto dto)
    {
        var curso = new Curso
        {
            Nombre = dto.Nombre,
            Descripcion = dto.Descripcion,
            Precio = dto.Precio,
            ImagenUrl = dto.ImagenUrl,
            Activo = true,
            Videos = dto.Videos.Select((v, index) => new Video
            {
                Titulo = v.Titulo,
                Descripcion = v.Descripcion,
                VideoUrl = v.VideoUrl,
                Orden = v.Orden > 0 ? v.Orden : index + 1,
                DuracionMinutos = v.DuracionMinutos
            }).ToList()
        };

        await _unitOfWork.Cursos.AddAsync(curso);
        await _unitOfWork.SaveChangesAsync();

        return (await GetByIdAsync(curso.Id, null))!;
    }

    public async Task<CursoDetalleDto> ActualizarAsync(int id, CrearCursoDto dto)
    {
        var curso = await _unitOfWork.Cursos.GetByIdConVideosAsync(id)
            ?? throw new NotFoundException("Curso", id);

        curso.Nombre = dto.Nombre;
        curso.Descripcion = dto.Descripcion;
        curso.Precio = dto.Precio;
        curso.ImagenUrl = dto.ImagenUrl;

        _unitOfWork.Cursos.Update(curso);
        await _unitOfWork.SaveChangesAsync();

        return (await GetByIdAsync(id, null))!;
    }

    public async Task EliminarAsync(int id)
    {
        var curso = await _unitOfWork.Cursos.GetByIdAsync(id)
            ?? throw new NotFoundException("Curso", id);

        curso.Activo = false;
        _unitOfWork.Cursos.Update(curso);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task HabilitarAccesoAsync(int usuarioId, int cursoId, int pagoId)
    {
        // Verificar que no tenga acceso ya
        if (await _unitOfWork.Cursos.UsuarioTieneAccesoAsync(usuarioId, cursoId))
            throw new BusinessException("El usuario ya tiene acceso a este curso.");

        var acceso = new UsuarioCurso
        {
            UsuarioId = usuarioId,
            CursoId = cursoId,
            FechaCompra = DateTime.UtcNow,
            PagoId = pagoId
        };

        // TODO: Necesita un repositorio específico para UsuarioCurso
        // Por ahora se accede directamente al contexto vía una extensión del UnitOfWork
        await _unitOfWork.SaveChangesAsync();
    }
}
