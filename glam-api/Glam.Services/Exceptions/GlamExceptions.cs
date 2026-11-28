namespace Glam.Services.Exceptions;

/// <summary>
/// Excepción base del sistema Glam.
/// Todas las excepciones de negocio heredan de esta.
/// </summary>
public class GlamException : Exception
{
    public GlamException(string message) : base(message) { }
    public GlamException(string message, Exception innerException) : base(message, innerException) { }
}

/// <summary>
/// Error de regla de negocio. Ej: stock insuficiente, cupón inválido, email duplicado.
/// Se traduce en un HTTP 400 Bad Request.
/// </summary>
public class BusinessException : GlamException
{
    public BusinessException(string message) : base(message) { }
}

/// <summary>
/// Recurso no encontrado. Ej: producto con Id que no existe.
/// Se traduce en un HTTP 404 Not Found.
/// </summary>
public class NotFoundException : GlamException
{
    public NotFoundException(string message) : base(message) { }
    public NotFoundException(string entidad, int id)
        : base($"{entidad} con Id {id} no encontrado.") { }
}

/// <summary>
/// Acceso no autorizado. Ej: credenciales incorrectas, token inválido.
/// Se traduce en un HTTP 401 Unauthorized.
/// </summary>
public class UnauthorizedException : GlamException
{
    public UnauthorizedException(string message) : base(message) { }
}

/// <summary>
/// Acceso prohibido. El usuario está autenticado pero no tiene permisos.
/// Se traduce en un HTTP 403 Forbidden.
/// </summary>
public class ForbiddenException : GlamException
{
    public ForbiddenException(string message) : base(message) { }
}
