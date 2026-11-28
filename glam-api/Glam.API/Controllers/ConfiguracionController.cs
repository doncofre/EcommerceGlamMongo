using Glam.Data.Context;
using Glam.Data.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Driver;

namespace Glam.API.Controllers;

// =============================================
// CONFIGURACIÓN DEL SISTEMA
// Maneja ajustes globales: cuenta bancaria, etc.
// GET público (checkout lo necesita sin login).
// PUT solo admin.
// =============================================

[ApiController]
[Route("api/[controller]")]
public class ConfiguracionController : ControllerBase
{
    private readonly GlamDbContext _context;

    public ConfiguracionController(GlamDbContext context)
    {
        _context = context;
    }

    /// <summary>
    /// Devuelve los datos de la cuenta bancaria para transferencias.
    /// Público: el checkout los necesita sin autenticación.
    /// </summary>
    [HttpGet("cuenta-bancaria")]
    public async Task<IActionResult> GetCuentaBancaria()
    {
        var claves = new[]
        {
            "cuenta_bancaria_banco",
            "cuenta_bancaria_titular",
            "cuenta_bancaria_cbu",
            "cuenta_bancaria_alias",
            "cuenta_bancaria_cuit"
        };

        var configs = (await _context.ConfiguracionesSistema.ToListAsync(
                Builders<ConfiguracionSistema>.Filter.In(c => c.Clave, claves)))
            .ToDictionary(c => c.Clave, c => c.Valor);

        return Ok(new
        {
            banco   = configs.GetValueOrDefault("cuenta_bancaria_banco",   ""),
            titular = configs.GetValueOrDefault("cuenta_bancaria_titular", ""),
            cbu     = configs.GetValueOrDefault("cuenta_bancaria_cbu",     ""),
            alias   = configs.GetValueOrDefault("cuenta_bancaria_alias",   ""),
            cuit    = configs.GetValueOrDefault("cuenta_bancaria_cuit",    "")
        });
    }

    /// <summary>
    /// Actualiza los datos de la cuenta bancaria (solo admin).
    /// Hace un upsert: si la clave existe la actualiza, si no la crea.
    /// </summary>
    [HttpPut("cuenta-bancaria")]
    [Authorize(Policy = "SoloAdmin")]
    public async Task<IActionResult> PutCuentaBancaria([FromBody] CuentaBancariaRequest dto)
    {
        await UpsertAsync("cuenta_bancaria_banco",   dto.Banco   ?? "");
        await UpsertAsync("cuenta_bancaria_titular", dto.Titular ?? "");
        await UpsertAsync("cuenta_bancaria_cbu",     dto.Cbu     ?? "");
        await UpsertAsync("cuenta_bancaria_alias",   dto.Alias   ?? "");
        await UpsertAsync("cuenta_bancaria_cuit",    dto.Cuit    ?? "");

        await _context.SaveChangesAsync();

        return Ok(new { mensaje = "Cuenta bancaria actualizada correctamente." });
    }

    // --- Helper privado ---

    private async Task UpsertAsync(string clave, string valor)
    {
        var config = await _context.ConfiguracionesSistema.FindAsync(clave);
        if (config == null)
        {
            _context.ConfiguracionesSistema.Add(new ConfiguracionSistema { Clave = clave, Valor = valor });
        }
        else
        {
            config.Valor = valor;
        }
    }
}

/// <summary>DTO para actualizar la cuenta bancaria.</summary>
public class CuentaBancariaRequest
{
    public string? Banco   { get; set; }
    public string? Titular { get; set; }
    public string? Cbu     { get; set; }
    public string? Alias   { get; set; }
    public string? Cuit    { get; set; }
}
