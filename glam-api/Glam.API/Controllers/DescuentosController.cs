using Glam.Services.DTOs.Descuentos;
using Glam.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Glam.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class DescuentosController : ControllerBase
{
    private readonly IDescuentoService _descuentoService;

    public DescuentosController(IDescuentoService descuentoService)
    {
        _descuentoService = descuentoService;
    }

    /// <summary>Valida un cupón de descuento (acceso público para que el cliente lo use).</summary>
    [HttpGet("cupones/validar/{codigo}")]
    public async Task<IActionResult> ValidarCupon(string codigo)
    {
        var cupon = await _descuentoService.ValidarCuponAsync(codigo);
        if (cupon == null) return NotFound(new { mensaje = "Cupón inválido o expirado." });
        return Ok(cupon);
    }

    /// <summary>Calcula el descuento total para un monto dado.</summary>
    [HttpPost("calcular")]
    public async Task<IActionResult> Calcular([FromBody] CalcularDescuentoDto dto)
    {
        var resultado = await _descuentoService.CalcularDescuentoAsync(dto);
        return Ok(resultado);
    }

    // --- Gestión de descuentos (solo admin) ---

    [HttpGet]
    [Authorize(Policy = "SoloAdmin")]
    public async Task<IActionResult> GetTodos()
    {
        var descuentos = await _descuentoService.GetTodosAsync();
        return Ok(descuentos);
    }

    /// <summary>Obtiene un descuento por Id (solo admin).</summary>
    [HttpGet("{id:int}")]
    [Authorize(Policy = "SoloAdmin")]
    public async Task<IActionResult> GetById(int id)
    {
        var descuento = (await _descuentoService.GetTodosAsync()).FirstOrDefault(d => d.Id == id);
        if (descuento == null)
            return NotFound(new { exito = false, mensaje = $"No existe el descuento {id}." });
        return Ok(descuento);
    }

    [HttpPost]
    [Authorize(Policy = "SoloAdmin")]
    public async Task<IActionResult> Crear([FromBody] CrearDescuentoDto dto)
    {
        var descuento = await _descuentoService.CrearAsync(dto);
        return CreatedAtAction(nameof(GetById), new { id = descuento.Id }, descuento);
    }

    [HttpPut("{id}")]
    [Authorize(Policy = "SoloAdmin")]
    public async Task<IActionResult> Actualizar(int id, [FromBody] CrearDescuentoDto dto)
    {
        var descuento = await _descuentoService.ActualizarAsync(id, dto);
        return Ok(descuento);
    }

    [HttpDelete("{id}")]
    [Authorize(Policy = "SoloAdmin")]
    public async Task<IActionResult> Eliminar(int id)
    {
        await _descuentoService.EliminarAsync(id);
        return NoContent();
    }

    // --- Gestión de cupones (solo admin) ---

    [HttpGet("cupones")]
    [Authorize(Policy = "SoloAdmin")]
    public async Task<IActionResult> GetCupones()
    {
        var cupones = await _descuentoService.GetTodosCuponesAsync();
        return Ok(cupones);
    }

    [HttpPost("cupones")]
    [Authorize(Policy = "SoloAdmin")]
    public async Task<IActionResult> CrearCupon([FromBody] CrearCuponDto dto)
    {
        var cupon = await _descuentoService.CrearCuponAsync(dto);
        return StatusCode(StatusCodes.Status201Created, cupon);
    }

    [HttpDelete("cupones/{id}")]
    [Authorize(Policy = "SoloAdmin")]
    public async Task<IActionResult> EliminarCupon(int id)
    {
        await _descuentoService.EliminarCuponAsync(id);
        return NoContent();
    }
}
