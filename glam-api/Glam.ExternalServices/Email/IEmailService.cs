namespace Glam.ExternalServices.Email;

/// <summary>
/// Servicio de envío de emails transaccionales.
/// La implementación concreta usa SendGrid; se puede cambiar sin tocar el resto del sistema.
/// </summary>
public interface IEmailService
{
    /// <summary>Envía el email de confirmación de cuenta al usuario recién registrado.</summary>
    Task EnviarConfirmacionCuentaAsync(string emailDestino, string nombreUsuario, string urlConfirmacion);

    /// <summary>Envía el email de reset de contraseña.</summary>
    Task EnviarResetPasswordAsync(string emailDestino, string nombreUsuario, string urlReset);
}
