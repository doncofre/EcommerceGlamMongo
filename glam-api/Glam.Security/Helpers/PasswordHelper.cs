namespace Glam.Security.Helpers;

/// <summary>
/// Utilidades para el manejo seguro de contraseñas usando BCrypt.
/// BCrypt incluye el salt automáticamente y es resistente a ataques de fuerza bruta.
/// </summary>
public static class PasswordHelper
{
    /// <summary>
    /// Genera el hash de una contraseña en texto plano.
    /// Se llama al registrar un usuario o al cambiar su contraseña.
    /// </summary>
    public static string Hashear(string password)
    {
        // WorkFactor 12 es un buen balance entre seguridad y rendimiento
        return BCrypt.Net.BCrypt.HashPassword(password, workFactor: 12);
    }

    /// <summary>
    /// Verifica si una contraseña en texto plano coincide con su hash almacenado.
    /// Se llama durante el proceso de login.
    /// </summary>
    public static bool Verificar(string password, string hash)
    {
        return BCrypt.Net.BCrypt.Verify(password, hash);
    }
}
