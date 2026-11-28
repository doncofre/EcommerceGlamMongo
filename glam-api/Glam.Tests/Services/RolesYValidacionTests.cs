using System.ComponentModel.DataAnnotations;
using Glam.Data.Entities;
using Glam.Services.DTOs.Auth;
using Glam.Services.DTOs.Productos;
using Xunit;

namespace Glam.Tests.Services;

/// <summary>
/// Roles "user"/"admin" y validaciones de los DTOs (las que devuelven 400 en la API).
/// </summary>
public class RolesYValidacionTests
{
    [Theory]
    [InlineData(1, "admin")] // Administrador
    [InlineData(2, "admin")] // Empleado
    [InlineData(3, "user")]  // Mayorista
    [InlineData(4, "user")]  // Minorista
    [InlineData(5, "user")]  // Cliente Habitual
    public void Rol_SeDerivaDelTipoDeUsuario(int tipoUsuarioId, string rolEsperado)
    {
        Assert.Equal(rolEsperado, Roles.DeTipoUsuario(tipoUsuarioId));
    }

    [Fact]
    public void Registro_PorDefecto_TieneRolUser()
    {
        Assert.Equal(Roles.User, Roles.DeTipoUsuario(Roles.TipoUsuarioPorDefecto));
    }

    private static List<ValidationResult> Validar(object dto)
    {
        var resultados = new List<ValidationResult>();
        Validator.TryValidateObject(dto, new ValidationContext(dto), resultados, validateAllProperties: true);
        return resultados;
    }

    [Fact]
    public void Registro_Valido_NoTieneErrores()
    {
        var dto = new RegistrarUsuarioDto
        {
            Nombre = "María", Apellido = "González", DNI = "30123456",
            Email = "maria@mail.com", Password = "Clave1234"
        };
        Assert.Empty(Validar(dto));
    }

    [Fact]
    public void Registro_EmailInvalidoYPasswordCorta_DevuelveMensajes()
    {
        var dto = new RegistrarUsuarioDto
        {
            Nombre = "María", Apellido = "González",
            Email = "no-es-un-email", Password = "123"
        };
        var errores = Validar(dto).Select(e => e.ErrorMessage).ToList();
        Assert.Contains("El email no tiene un formato válido.", errores);
        Assert.Contains("La contraseña debe tener al menos 8 caracteres.", errores);
    }

    [Fact]
    public void Producto_PrecioCeroYStockNegativo_EsInvalido()
    {
        var dto = new CrearProductoDto { CategoriaId = 1, Nombre = "Esmalte", PrecioVenta = 0, Stock = -1 };
        var campos = Validar(dto).SelectMany(e => e.MemberNames).ToList();
        Assert.Contains(nameof(CrearProductoDto.PrecioVenta), campos);
        Assert.Contains(nameof(CrearProductoDto.Stock), campos);
    }

    [Fact]
    public void Producto_SinCategoria_EsInvalido()
    {
        var dto = new CrearProductoDto { CategoriaId = 0, Nombre = "Esmalte", PrecioVenta = 100 };
        Assert.Contains(Validar(dto), e => e.MemberNames.Contains(nameof(CrearProductoDto.CategoriaId)));
    }
}
