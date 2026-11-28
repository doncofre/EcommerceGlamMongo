using Glam.Data.Entities;
using Glam.Data.Repositories.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Glam.API.Controllers;

/// <summary>Proveedores de mercadería (para registrar compras/ingresos).</summary>
[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = "SoloAdmin")]
public class ProveedoresController : ControllerBase
{
    private readonly IUnitOfWork _unitOfWork;

    public ProveedoresController(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    /// <summary>Lista los proveedores activos, ordenados por nombre.</summary>
    [HttpGet]
    public async Task<IActionResult> GetTodos()
    {
        var proveedores = await _unitOfWork.Proveedores.GetAllAsync();
        return Ok(proveedores
            .Where(p => p.Activo)
            .OrderBy(p => p.Nombre)
            .Select(p => new ProveedorDto(p.Id, p.Nombre, p.Telefono, p.Email)));
    }

    /// <summary>Crea un proveedor. Si ya existe uno activo con el mismo nombre, devuelve ese.</summary>
    [HttpPost]
    public async Task<IActionResult> Crear([FromBody] CrearProveedorDto dto)
    {
        var nombre = dto.Nombre?.Trim();
        if (string.IsNullOrEmpty(nombre))
            return BadRequest(new { mensaje = "El nombre del proveedor es obligatorio." });
        if (nombre.Length > 150)
            return BadRequest(new { mensaje = "El nombre no puede superar 150 caracteres." });

        var existente = (await _unitOfWork.Proveedores.GetAllAsync())
            .FirstOrDefault(p => p.Activo && string.Equals(p.Nombre.Trim(), nombre, StringComparison.OrdinalIgnoreCase));
        if (existente != null)
            return Ok(new ProveedorDto(existente.Id, existente.Nombre, existente.Telefono, existente.Email));

        var proveedor = new Proveedor
        {
            Nombre = nombre,
            Telefono = string.IsNullOrWhiteSpace(dto.Telefono) ? null : dto.Telefono.Trim(),
            Email = string.IsNullOrWhiteSpace(dto.Email) ? null : dto.Email.Trim(),
            Activo = true
        };
        await _unitOfWork.Proveedores.AddAsync(proveedor);
        await _unitOfWork.SaveChangesAsync();

        return StatusCode(StatusCodes.Status201Created,
            new ProveedorDto(proveedor.Id, proveedor.Nombre, proveedor.Telefono, proveedor.Email));
    }

    public record ProveedorDto(int Id, string Nombre, string? Telefono, string? Email);
    public record CrearProveedorDto(string? Nombre, string? Telefono, string? Email);
}
