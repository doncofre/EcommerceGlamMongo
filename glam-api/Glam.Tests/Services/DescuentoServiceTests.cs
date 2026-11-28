using Glam.Data.Entities;
using Glam.Data.Repositories.Interfaces;
using Glam.Services.DTOs.Descuentos;
using Glam.Services.Implementations;
using Moq;
using Xunit;

namespace Glam.Tests.Services;

/// <summary>
/// Tests del DescuentoService.
/// Verifica que la lógica de descuentos sea correcta.
///
/// Regla de negocio a testear:
/// - Se aplica el MAYOR descuento disponible (no se acumulan).
/// - El cupón se SUMA al descuento principal.
/// </summary>
public class DescuentoServiceTests
{
    private readonly Mock<IUnitOfWork> _unitOfWorkMock;
    private readonly DescuentoService _service;

    public DescuentoServiceTests()
    {
        _unitOfWorkMock = new Mock<IUnitOfWork>();
        _service = new DescuentoService(_unitOfWorkMock.Object);
    }

    [Fact]
    public async Task CalcularDescuento_SinDescuentos_DevuelveCero()
    {
        // Arrange: no hay descuentos vigentes
        _unitOfWorkMock.Setup(u => u.Descuentos.GetDescuentosVigentesAsync(It.IsAny<DateTime>()))
            .ReturnsAsync(new List<Descuento>());
        _unitOfWorkMock.Setup(u => u.Cupones.EsValidoAsync(It.IsAny<string>(), It.IsAny<DateTime>()))
            .ReturnsAsync(false);

        var request = new CalcularDescuentoDto { MontoBase = 1000 };

        // Act
        var resultado = await _service.CalcularDescuentoAsync(request);

        // Assert
        Assert.Equal(0, resultado.PorcentajeDescuentoPrincipal);
        Assert.Equal(0, resultado.PorcentajeCupon);
        Assert.Equal(1000, resultado.MontoFinal);
    }

    [Fact]
    public async Task CalcularDescuento_ConVariosDescuentos_TomaSoloElMayor()
    {
        // Arrange: hay un descuento global del 10% y uno del 30%
        var descuentos = new List<Descuento>
        {
            new Descuento { Porcentaje = 10, TipoDescuentoId = 1 }, // Global
            new Descuento { Porcentaje = 30, TipoDescuentoId = 1 }  // Global
        };

        _unitOfWorkMock.Setup(u => u.Descuentos.GetDescuentosVigentesAsync(It.IsAny<DateTime>()))
            .ReturnsAsync(descuentos);

        var request = new CalcularDescuentoDto { MontoBase = 1000 };

        // Act
        var resultado = await _service.CalcularDescuentoAsync(request);

        // Assert: solo se aplica el 30%, no ambos
        Assert.Equal(30, resultado.PorcentajeDescuentoPrincipal);
        Assert.Equal(700, resultado.MontoFinal); // 1000 - 30% = 700
    }

    [Fact]
    public async Task CalcularDescuento_ConCupon_SumaCuponAlDescuentoPrincipal()
    {
        // Arrange: descuento global 30% + cupón 5%
        var descuentos = new List<Descuento>
        {
            new Descuento { Porcentaje = 30, TipoDescuentoId = 1 }
        };
        var cupon = new Cupon { Codigo = "TEST5", Porcentaje = 5 };

        _unitOfWorkMock.Setup(u => u.Descuentos.GetDescuentosVigentesAsync(It.IsAny<DateTime>()))
            .ReturnsAsync(descuentos);
        _unitOfWorkMock.Setup(u => u.Cupones.EsValidoAsync("TEST5", It.IsAny<DateTime>()))
            .ReturnsAsync(true);
        _unitOfWorkMock.Setup(u => u.Cupones.GetPorCodigoAsync("TEST5"))
            .ReturnsAsync(cupon);

        var request = new CalcularDescuentoDto { MontoBase = 1000, CodigoCupon = "TEST5" };

        // Act
        var resultado = await _service.CalcularDescuentoAsync(request);

        // Assert: 30% (principal) + 5% (cupón) = 35% total, 1000 * 0.65 = 650
        Assert.Equal(30, resultado.PorcentajeDescuentoPrincipal);
        Assert.Equal(5, resultado.PorcentajeCupon);
        Assert.Equal(35, resultado.PorcentajeTotal);
        Assert.Equal(650, resultado.MontoFinal);
    }
}
