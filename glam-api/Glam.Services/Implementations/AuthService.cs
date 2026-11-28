using Glam.Data.Context;
using Glam.Data.Entities;
using Glam.Data.Repositories.Interfaces;
using Glam.ExternalServices.Email;
using Glam.Security.Google;
using Glam.Security.Helpers;
using Glam.Security.JWT;
using Glam.Services.DTOs.Auth;
using Glam.Services.Exceptions;
using Glam.Services.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;

namespace Glam.Services.Implementations;

public class AuthService : IAuthService
{
    private readonly IUnitOfWork   _unitOfWork;
    private readonly GlamDbContext _context;
    private readonly IJwtService   _jwtService;
    private readonly JwtSettings   _jwtSettings;
    private readonly IEmailService _emailService;
    private readonly string        _frontendUrl;
    private readonly IGoogleTokenValidator _google;

    /// <summary>
    /// Auth:RequerirConfirmacionEmail. Si es false (por defecto), la cuenta queda activa al
    /// registrarse y se puede iniciar sesión enseguida (no hace falta configurar SendGrid).
    /// </summary>
    private readonly bool _requerirConfirmacionEmail;

    public AuthService(
        IUnitOfWork unitOfWork,
        GlamDbContext context,
        IJwtService jwtService,
        IOptions<JwtSettings> jwtSettings,
        IEmailService emailService,
        IConfiguration config,
        IGoogleTokenValidator google)
    {
        _google       = google;
        _unitOfWork   = unitOfWork;
        _context      = context;
        _jwtService   = jwtService;
        _jwtSettings  = jwtSettings.Value;
        _emailService = emailService;
        _frontendUrl  = config["FrontendUrl"] ?? "http://localhost:3000";
        _requerirConfirmacionEmail =
            bool.TryParse(config["Auth:RequerirConfirmacionEmail"], out var requerir) && requerir;
    }

    // ─── Login ────────────────────────────────────────────────

    public async Task<LoginResponseDto> LoginAsync(LoginRequestDto request)
    {
        var usuario = await _unitOfWork.Usuarios.GetPorEmailAsync(request.Email)
            ?? throw new UnauthorizedException("Email o contraseña incorrectos.");

        if (!usuario.Activo)
            throw new UnauthorizedException("La cuenta está desactivada.");

        if (!PasswordHelper.Verificar(request.Password, usuario.PasswordHash))
            throw new UnauthorizedException("Email o contraseña incorrectos.");

        // Bloquear si el email no está confirmado
        if (!usuario.EmailConfirmado)
            throw new UnauthorizedException("Debés confirmar tu email antes de iniciar sesión. Revisá tu bandeja de entrada.");

        return await EmitirSesionAsync(usuario);
    }

    // ─── Login con Google ─────────────────────────────────────

    public async Task<LoginResponseDto> LoginConGoogleAsync(string credential)
    {
        if (string.IsNullOrEmpty(_google.ClientId))
            throw new BusinessException("El inicio de sesión con Google no está habilitado.");

        var datos = await _google.ValidarAsync(credential)
            ?? throw new UnauthorizedException("No se pudo verificar la cuenta de Google. Intentá de nuevo.");

        // Solo se confía en emails que Google ya verificó
        if (!datos.EmailVerificado)
            throw new UnauthorizedException("Tu email de Google no está verificado.");

        var email = datos.Email.ToLower().Trim();
        var usuario = await _unitOfWork.Usuarios.GetPorEmailAsync(email);

        if (usuario == null)
        {
            // GetPorEmailAsync solo trae activos: si el email existe, la cuenta está desactivada
            if (await _unitOfWork.Usuarios.ExisteEmailAsync(email))
                throw new UnauthorizedException("La cuenta está desactivada.");

            var nombre = Recortar(datos.Nombre, 100) ?? email.Split('@')[0];
            usuario = new Usuario
            {
                Nombre        = nombre,
                Apellido      = Recortar(datos.Apellido, 100) ?? string.Empty,
                // La columna DNI es obligatoria en la base y Google no lo informa:
                // queda vacío y el cliente lo puede completar desde "Mi cuenta".
                DNI           = string.Empty,
                Email         = email,
                TipoUsuarioId = Roles.TipoUsuarioPorDefecto, // rol "user" por defecto, igual que el registro normal
                // Contraseña aleatoria imposible de adivinar: entra con Google.
                // Si algún día quiere usar contraseña, puede usar "Olvidé mi contraseña".
                PasswordHash  = PasswordHelper.Hashear(GenerarToken()),
                FechaCreacion = DateTime.UtcNow,
                EmailConfirmado = true // Google ya verificó el email
            };
            await _unitOfWork.Usuarios.AddAsync(usuario);
            await _unitOfWork.SaveChangesAsync();

            usuario = await _unitOfWork.Usuarios.GetByIdConTipoAsync(usuario.Id)
                ?? throw new BusinessException("Error al obtener el usuario creado.");
        }
        else if (!usuario.EmailConfirmado)
        {
            // Cuenta creada con email/contraseña que nunca se confirmó: Google lo confirma
            usuario.EmailConfirmado = true;
            usuario.TokenConfirmacion = null;
            usuario.TokenConfirmacionExpira = null;
        }

        return await EmitirSesionAsync(usuario);
    }

    private static string? Recortar(string? texto, int max)
    {
        var t = texto?.Trim();
        if (string.IsNullOrEmpty(t)) return null;
        return t.Length > max ? t[..max] : t;
    }

    // Genera JWT + refresh token y registra el acceso (común a login normal y Google)
    private async Task<LoginResponseDto> EmitirSesionAsync(Usuario usuario)
    {
        usuario.UltimoAcceso = DateTime.UtcNow;
        _unitOfWork.Usuarios.Update(usuario);

        var jwt           = _jwtService.GenerarToken(usuario);
        var refreshTokenStr = _jwtService.GenerarRefreshToken();

        var refreshToken = new RefreshToken
        {
            UsuarioId      = usuario.Id,
            Token          = refreshTokenStr,
            FechaCreacion  = DateTime.UtcNow,
            FechaExpiracion = DateTime.UtcNow.AddDays(_jwtSettings.RefreshTokenExpirationDays)
        };

        await _unitOfWork.RefreshTokens.AddAsync(refreshToken);
        await _unitOfWork.SaveChangesAsync();

        return new LoginResponseDto
        {
            Token        = jwt,
            RefreshToken = refreshTokenStr,
            Expiracion   = DateTime.UtcNow.AddMinutes(_jwtSettings.ExpirationMinutes),
            Usuario      = MapearUsuarioResponse(usuario)
        };
    }

    // ─── Refresh Token ────────────────────────────────────────

    public async Task<LoginResponseDto> RefreshTokenAsync(string refreshToken)
    {
        var tokenGuardado = await _unitOfWork.RefreshTokens.GetPorTokenAsync(refreshToken)
            ?? throw new UnauthorizedException("Refresh token inválido.");

        if (tokenGuardado.FechaExpiracion < DateTime.UtcNow)
            throw new UnauthorizedException("El refresh token ha expirado. Por favor, inicie sesión nuevamente.");

        if (tokenGuardado.Usado || tokenGuardado.Revocado)
            throw new UnauthorizedException("El refresh token ya no es válido.");

        var usuario = tokenGuardado.Usuario;

        if (!usuario.Activo)
            throw new UnauthorizedException("La cuenta está desactivada.");

        tokenGuardado.Usado = true;

        var nuevoJwt      = _jwtService.GenerarToken(usuario);
        var nuevoRefreshStr = _jwtService.GenerarRefreshToken();

        var nuevoRefreshToken = new RefreshToken
        {
            UsuarioId      = usuario.Id,
            Token          = nuevoRefreshStr,
            FechaCreacion  = DateTime.UtcNow,
            FechaExpiracion = DateTime.UtcNow.AddDays(_jwtSettings.RefreshTokenExpirationDays)
        };

        await _unitOfWork.RefreshTokens.AddAsync(nuevoRefreshToken);
        await _unitOfWork.SaveChangesAsync();

        return new LoginResponseDto
        {
            Token        = nuevoJwt,
            RefreshToken = nuevoRefreshStr,
            Expiracion   = DateTime.UtcNow.AddMinutes(_jwtSettings.ExpirationMinutes),
            Usuario      = MapearUsuarioResponse(usuario)
        };
    }

    // ─── Registro ─────────────────────────────────────────────

    public async Task<UsuarioResponseDto> RegistrarAsync(RegistrarUsuarioDto request)
    {
        if (await _unitOfWork.Usuarios.ExisteEmailAsync(request.Email))
            throw new BusinessException("Ya existe un usuario registrado con ese email.");

        var token = GenerarToken();

        var usuario = new Usuario
        {
            Nombre        = request.Nombre,
            Apellido      = request.Apellido,
            DNI           = request.DNI,
            Email         = request.Email.ToLower().Trim(),
            Telefono      = request.Telefono,
            TipoUsuarioId = Roles.TipoUsuarioPorDefecto, // Minorista → rol "user" por defecto
            PasswordHash  = PasswordHelper.Hashear(request.Password),
            FechaCreacion = DateTime.UtcNow,

            // Si se requiere confirmación, la cuenta queda pendiente hasta confirmar el email
            EmailConfirmado           = !_requerirConfirmacionEmail,
            TokenConfirmacion         = _requerirConfirmacionEmail ? token : null,
            TokenConfirmacionExpira   = _requerirConfirmacionEmail ? DateTime.UtcNow.AddHours(24) : null,
        };

        await _unitOfWork.Usuarios.AddAsync(usuario);
        await _unitOfWork.SaveChangesAsync();

        // Enviar email de confirmación (fuera de la transacción para no afectar el registro si falla)
        if (_requerirConfirmacionEmail)
        {
            var urlConfirmacion = $"{_frontendUrl}/confirmar-email?token={token}";
            await _emailService.EnviarConfirmacionCuentaAsync(usuario.Email, usuario.Nombre, urlConfirmacion);
        }

        var usuarioConTipo = await _unitOfWork.Usuarios.GetByIdConTipoAsync(usuario.Id)
            ?? throw new BusinessException("Error al obtener el usuario creado.");

        return MapearUsuarioResponse(usuarioConTipo);
    }

    // ─── Confirmar email ──────────────────────────────────────

    public async Task ConfirmarEmailAsync(string token)
    {
        var usuario = await _context.Usuarios
            .FirstOrDefaultAsync(u => u.TokenConfirmacion == token)
            ?? throw new BusinessException("El link de confirmación no es válido.");

        if (usuario.EmailConfirmado)
            throw new BusinessException("El email ya fue confirmado anteriormente.");

        if (usuario.TokenConfirmacionExpira < DateTime.UtcNow)
            throw new BusinessException("El link de confirmación expiró. Pedí uno nuevo desde el login.");

        usuario.EmailConfirmado           = true;
        usuario.TokenConfirmacion         = null;
        usuario.TokenConfirmacionExpira   = null;

        await _context.SaveChangesAsync();
    }

    // ─── Reenviar confirmación ────────────────────────────────

    public async Task ReenviarConfirmacionAsync(string email)
    {
        var usuario = await _context.Usuarios
            .FirstOrDefaultAsync(u => u.Email == email.ToLower().Trim());

        // Respuesta genérica para no filtrar si el email existe
        if (usuario == null || usuario.EmailConfirmado) return;

        var token = GenerarToken();
        usuario.TokenConfirmacion       = token;
        usuario.TokenConfirmacionExpira = DateTime.UtcNow.AddHours(24);

        await _context.SaveChangesAsync();

        var urlConfirmacion = $"{_frontendUrl}/confirmar-email?token={token}";
        await _emailService.EnviarConfirmacionCuentaAsync(usuario.Email, usuario.Nombre, urlConfirmacion);
    }

    // ─── Olvidé mi contraseña ────────────────────────────────

    public async Task OlvidePasswordAsync(string email)
    {
        var usuario = await _context.Usuarios
            .FirstOrDefaultAsync(u => u.Email == email.ToLower().Trim());

        // Respuesta genérica para no filtrar si el email existe
        if (usuario == null || !usuario.Activo) return;

        var token = GenerarToken();
        usuario.TokenResetPassword       = token;
        usuario.TokenResetPasswordExpira = DateTime.UtcNow.AddHours(1);

        await _context.SaveChangesAsync();

        var urlReset = $"{_frontendUrl}/reset-password?token={token}";
        await _emailService.EnviarResetPasswordAsync(usuario.Email, usuario.Nombre, urlReset);
    }

    // ─── Reset password ──────────────────────────────────────

    public async Task ResetPasswordAsync(string token, string nuevaPassword)
    {
        var usuario = await _context.Usuarios
            .FirstOrDefaultAsync(u => u.TokenResetPassword == token)
            ?? throw new BusinessException("El link de reset no es válido o ya fue utilizado.");

        if (usuario.TokenResetPasswordExpira < DateTime.UtcNow)
            throw new BusinessException("El link de reset expiró. Pedí uno nuevo desde el login.");

        usuario.PasswordHash             = PasswordHelper.Hashear(nuevaPassword);
        usuario.TokenResetPassword       = null;
        usuario.TokenResetPasswordExpira = null;

        await _context.SaveChangesAsync();
    }

    // ─── Cerrar sesión ───────────────────────────────────────

    public async Task CerrarSesionAsync(int usuarioId)
    {
        await _unitOfWork.RefreshTokens.RevocarTodosDeUsuarioAsync(usuarioId);
        await _unitOfWork.SaveChangesAsync();
    }

    // ─── Helpers privados ────────────────────────────────────

    /// <summary>Genera un token URL-safe de 64 caracteres.</summary>
    private static string GenerarToken() =>
        Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(48))
               .Replace("+", "-").Replace("/", "_").Replace("=", "");

    private static UsuarioResponseDto MapearUsuarioResponse(Usuario usuario) => new()
    {
        Id            = usuario.Id,
        Nombre        = usuario.Nombre,
        Apellido      = usuario.Apellido,
        Email         = usuario.Email,
        DNI           = usuario.DNI,
        Telefono      = usuario.Telefono,
        TipoUsuarioId = usuario.TipoUsuarioId,
        TipoUsuario   = usuario.TipoUsuario?.Descripcion ?? string.Empty,
        Rol           = Roles.DeTipoUsuario(usuario.TipoUsuarioId),
        Activo        = usuario.Activo,
        FechaCreacion = usuario.FechaCreacion
    };
}
