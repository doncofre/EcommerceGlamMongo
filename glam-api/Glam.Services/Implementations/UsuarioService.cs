using Glam.Data.Context;
using Glam.Data.Entities;
using Glam.Data.Repositories.Interfaces;
using Glam.Security.Helpers;
using Glam.Services.DTOs.Auth;
using Glam.Services.DTOs.Usuarios;
using Glam.Services.Exceptions;
using Glam.Services.Interfaces;
using MongoDB.Driver;

namespace Glam.Services.Implementations;

public class UsuarioService : IUsuarioService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly GlamDbContext _context;

    public UsuarioService(IUnitOfWork unitOfWork, GlamDbContext context)
    {
        _unitOfWork = unitOfWork;
        _context = context;
    }

    public async Task<IEnumerable<UsuarioListadoDto>> GetTodosAsync()
    {
        var usuarios = await _unitOfWork.Usuarios.GetAllAsync();
        return usuarios.Select(u => new UsuarioListadoDto
        {
            Id = u.Id,
            Nombre = u.Nombre,
            Apellido = u.Apellido,
            Email = u.Email,
            Telefono = u.Telefono,
            TipoUsuarioId = u.TipoUsuarioId,
            TipoUsuario = u.TipoUsuario?.Descripcion ?? string.Empty,
            Activo = u.Activo,
            FechaCreacion = u.FechaCreacion
        });
    }

    public async Task<UsuarioResponseDto?> GetByIdAsync(int id)
    {
        var usuario = await _unitOfWork.Usuarios.GetByIdConTipoAsync(id);
        if (usuario == null) return null;

        return new UsuarioResponseDto
        {
            Id = usuario.Id,
            Nombre = usuario.Nombre,
            Apellido = usuario.Apellido,
            Email = usuario.Email,
            DNI = usuario.DNI,
            Telefono = usuario.Telefono,
            TipoUsuarioId = usuario.TipoUsuarioId,
            TipoUsuario = usuario.TipoUsuario?.Descripcion ?? string.Empty,
            Activo = usuario.Activo,
            FechaCreacion = usuario.FechaCreacion
        };
    }

    public async Task<UsuarioResponseDto> ActualizarAsync(int id, ActualizarUsuarioDto dto, int usuarioIdSolicitante)
    {
        var usuario = await _unitOfWork.Usuarios.GetByIdConTipoAsync(id)
            ?? throw new NotFoundException("Usuario", id);

        usuario.Nombre = dto.Nombre;
        usuario.Apellido = dto.Apellido;
        usuario.DNI = dto.DNI;
        usuario.Telefono = dto.Telefono;
        usuario.TipoUsuarioId = dto.TipoUsuarioId;

        _unitOfWork.Usuarios.Update(usuario);

        await _unitOfWork.AuditLogs.RegistrarAsync(new AuditLog
        {
            UsuarioId = usuarioIdSolicitante,
            Accion = "ActualizoUsuario",
            Entidad = "Usuario",
            EntidadId = id,
            Fecha = DateTime.UtcNow
        });

        await _unitOfWork.SaveChangesAsync();

        return (await GetByIdAsync(id))!;
    }

    public async Task<UsuarioResponseDto> ActualizarPerfilAsync(int id, ActualizarPerfilDto dto)
    {
        var usuario = await _unitOfWork.Usuarios.GetByIdConTipoAsync(id)
            ?? throw new NotFoundException("Usuario", id);

        var nombre = dto.Nombre?.Trim();
        if (string.IsNullOrEmpty(nombre))
            throw new BusinessException("El nombre es obligatorio.");
        if (nombre.Length > 100 || (dto.Apellido?.Trim().Length ?? 0) > 100)
            throw new BusinessException("Nombre y apellido no pueden superar 100 caracteres.");

        // DNI: solo números (se aceptan puntos o espacios y se quitan), 7 u 8 dígitos
        var dni = new string((dto.DNI ?? string.Empty).Where(char.IsDigit).ToArray());
        if (dni.Length > 0 && (dni.Length < 7 || dni.Length > 8))
            throw new BusinessException("El DNI debe tener 7 u 8 números.");

        var telefono = dto.Telefono?.Trim();
        if (telefono?.Length > 30)
            throw new BusinessException("El teléfono no puede superar 30 caracteres.");

        usuario.Nombre = nombre;
        usuario.Apellido = dto.Apellido?.Trim() ?? string.Empty;
        usuario.DNI = dni; // la columna es obligatoria: vacío si no lo carga
        usuario.Telefono = string.IsNullOrEmpty(telefono) ? null : telefono;
        _unitOfWork.Usuarios.Update(usuario);
        await _unitOfWork.SaveChangesAsync();

        return (await GetByIdAsync(id))!;
    }

    public async Task CambiarPasswordAsync(int id, CambiarPasswordDto dto)
    {
        var usuario = await _unitOfWork.Usuarios.GetByIdAsync(id)
            ?? throw new NotFoundException("Usuario", id);

        if (!PasswordHelper.Verificar(dto.PasswordActual, usuario.PasswordHash))
            throw new BusinessException("La contraseña actual es incorrecta.");

        usuario.PasswordHash = PasswordHelper.Hashear(dto.PasswordNuevo);
        _unitOfWork.Usuarios.Update(usuario);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task<UsuarioListadoDto> CambiarRolAsync(int id, int nuevoTipoUsuarioId, int adminId)
    {
        // Validar que el tipo de usuario exista (1-5)
        if (nuevoTipoUsuarioId < 1 || nuevoTipoUsuarioId > 5)
            throw new BusinessException("Tipo de usuario inválido.");

        var usuario = await _unitOfWork.Usuarios.GetByIdAsync(id)
            ?? throw new NotFoundException("Usuario", id);

        // Evitar que el admin se cambie su propio rol por accidente
        if (usuario.Id == adminId)
            throw new BusinessException("No podés cambiar tu propio rol.");

        usuario.TipoUsuarioId = nuevoTipoUsuarioId;
        _unitOfWork.Usuarios.Update(usuario);
        await _unitOfWork.SaveChangesAsync();

        return new UsuarioListadoDto
        {
            Id = usuario.Id,
            Nombre = usuario.Nombre,
            Apellido = usuario.Apellido,
            Email = usuario.Email,
            Telefono = usuario.Telefono,
            TipoUsuarioId = usuario.TipoUsuarioId,
            TipoUsuario = nuevoTipoUsuarioId switch
            {
                1 => "Administrador",
                2 => "Empleado",
                3 => "Mayorista",
                4 => "Minorista",
                5 => "Cliente Habitual",
                _ => "Desconocido"
            },
            Activo = usuario.Activo,
            FechaCreacion = usuario.FechaCreacion
        };
    }

    public async Task DesactivarAsync(int id, int usuarioIdSolicitante)
    {
        var usuario = await _unitOfWork.Usuarios.GetByIdAsync(id)
            ?? throw new NotFoundException("Usuario", id);

        usuario.Activo = false;
        _unitOfWork.Usuarios.Update(usuario);

        await _unitOfWork.AuditLogs.RegistrarAsync(new AuditLog
        {
            UsuarioId = usuarioIdSolicitante,
            Accion = "DesactivoUsuario",
            Entidad = "Usuario",
            EntidadId = id,
            Fecha = DateTime.UtcNow
        });

        await _unitOfWork.SaveChangesAsync();
    }

    public async Task<IEnumerable<DireccionEnvioDto>> GetDireccionesAsync(int usuarioId)
    {
        var direcciones = await _context.DireccionesEnvio.ToListAsync(
            d => d.UsuarioId == usuarioId && d.Activo,
            q => q.SortByDescending(d => d.EsPrincipal));

        return direcciones.Select(MapearDireccion);
    }

    public async Task<DireccionEnvioDto> AgregarDireccionAsync(int usuarioId, CrearDireccionDto dto)
    {
        // Si es la primera dirección o se marca como principal,
        // desmarcar las otras para que solo haya una principal.
        if (dto.EsPrincipal)
        {
            var anteriores = await _context.DireccionesEnvio.ToListAsync(
                d => d.UsuarioId == usuarioId && d.EsPrincipal && d.Activo);
            foreach (var ant in anteriores)
                ant.EsPrincipal = false;
        }

        var direccion = new DireccionEnvio
        {
            UsuarioId = usuarioId,
            Provincia = dto.Provincia,
            Ciudad = dto.Ciudad,
            Calle = dto.Calle,
            Piso = dto.Piso,
            CodigoPostal = dto.CodigoPostal,
            EsPrincipal = dto.EsPrincipal,
            Activo = true
        };

        _context.DireccionesEnvio.Add(direccion);
        await _context.SaveChangesAsync();

        return MapearDireccion(direccion);
    }

    public async Task<DireccionEnvioDto> ActualizarDireccionAsync(int direccionId, CrearDireccionDto dto)
    {
        var direccion = await _context.DireccionesEnvio.FindAsync(direccionId)
            ?? throw new NotFoundException("DireccionEnvio", direccionId);

        direccion.Provincia = dto.Provincia;
        direccion.Ciudad = dto.Ciudad;
        direccion.Calle = dto.Calle;
        direccion.Piso = dto.Piso;
        direccion.CodigoPostal = dto.CodigoPostal;

        await _context.SaveChangesAsync();
        return MapearDireccion(direccion);
    }

    public async Task EliminarDireccionAsync(int direccionId, int usuarioId)
    {
        var direccion = await _context.DireccionesEnvio
            .FirstOrDefaultAsync(d => d.Id == direccionId && d.UsuarioId == usuarioId)
            ?? throw new NotFoundException("DireccionEnvio", direccionId);

        // Soft delete
        direccion.Activo = false;
        await _context.SaveChangesAsync();
    }

    public async Task SetDireccionPrincipalAsync(int direccionId, int usuarioId)
    {
        // Desmarcar todas las principales del usuario
        var anteriores = await _context.DireccionesEnvio.ToListAsync(
            d => d.UsuarioId == usuarioId && d.EsPrincipal && d.Activo);
        foreach (var ant in anteriores)
            ant.EsPrincipal = false;

        // Marcar la nueva
        var nueva = await _context.DireccionesEnvio
            .FirstOrDefaultAsync(d => d.Id == direccionId && d.UsuarioId == usuarioId && d.Activo)
            ?? throw new NotFoundException("DireccionEnvio", direccionId);

        nueva.EsPrincipal = true;
        await _context.SaveChangesAsync();
    }

    private static DireccionEnvioDto MapearDireccion(DireccionEnvio d) => new()
    {
        Id = d.Id,
        Provincia = d.Provincia,
        Ciudad = d.Ciudad,
        Calle = d.Calle,
        Piso = d.Piso,
        CodigoPostal = d.CodigoPostal,
        EsPrincipal = d.EsPrincipal
    };
}
