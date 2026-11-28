using Glam.Services.DTOs.Productos;
using Glam.Services.Helpers;
using Glam.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Glam.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProductosController : ControllerBase
{
    private readonly IProductoService _productoService;
    private readonly ICategoriaService _categoriaService;
    private readonly IWebHostEnvironment _env;

    private static readonly string[] _extensionesPermitidas = [".jpg", ".jpeg", ".png", ".webp", ".gif"];

    public ProductosController(IProductoService productoService, ICategoriaService categoriaService, IWebHostEnvironment env)
    {
        _productoService = productoService;
        _categoriaService = categoriaService;
        _env = env;
    }

    /// <summary>Lista productos con filtros opcionales y paginación (público).</summary>
    [HttpGet]
    public async Task<IActionResult> GetTodos(
        [FromQuery] string? busqueda,
        [FromQuery] int? categoriaId,
        [FromQuery] bool? soloConStock,
        [FromQuery] string? orden,
        [FromQuery] int pagina = 1,
        [FromQuery] int porPagina = 20,
        [FromQuery] int? page = null,
        [FromQuery] int? limit = null)
    {
        // Paginación estándar ?page=&limit= (alias de pagina/porPagina)
        if (page.HasValue) pagina = page.Value;
        if (limit.HasValue) porPagina = limit.Value;
        if (pagina < 1)
            return BadRequest(new { exito = false, mensaje = "El parámetro page debe ser mayor o igual a 1." });
        if (porPagina < 1 || porPagina > 100)
            return BadRequest(new { exito = false, mensaje = "El parámetro limit debe estar entre 1 y 100." });

        var todos = await _productoService.GetTodosAsync();

        // Aplicar filtros en memoria (simple, funciona bien con el volumen esperado)
        var filtrados = todos.AsEnumerable();

        if (!string.IsNullOrWhiteSpace(busqueda))
        {
            // Cada palabra debe aparecer en algún campo (ej: "esmalte city girl")
            var palabras = BusquedaHelper.ObtenerPalabras(busqueda);
            filtrados = filtrados.Where(p => BusquedaHelper.Coincide(palabras,
                p.Nombre, p.Marca, p.CodigoBarra, p.Variante, p.Descripcion, p.CategoriaNombre));
        }

        if (categoriaId.HasValue)
        {
            // Incluir la categoría elegida y todas sus subcategorías (cualquier profundidad)
            var ids = new HashSet<int> { categoriaId.Value };
            var arbol = await _categoriaService.GetTodasAsync();
            void Recorrer(IEnumerable<CategoriaDto> nodos, bool dentro)
            {
                foreach (var n in nodos)
                {
                    var incluir = dentro || n.Id == categoriaId.Value;
                    if (incluir) ids.Add(n.Id);
                    Recorrer(n.Subcategorias, incluir);
                }
            }
            Recorrer(arbol, false);
            filtrados = filtrados.Where(p => ids.Contains(p.CategoriaId));
        }

        if (soloConStock == true)
            filtrados = filtrados.Where(p => p.Stock > 0);

        // Solo mostrar activos en el catálogo público
        filtrados = filtrados.Where(p => p.Activo);

        // Ordenamiento elegido por el usuario. Siempre primero los que tienen stock
        // y, dentro de esos, los que tienen foto; después se aplica el criterio elegido.
        static bool TieneFoto(ProductoListadoDto p) => !string.IsNullOrWhiteSpace(p.ImagenUrl);
        var conStock = filtrados
            .OrderByDescending(p => p.Stock > 0)
            .ThenByDescending(TieneFoto);
        IOrderedEnumerable<ProductoListadoDto> ordenados;

        switch (orden?.ToLower())
        {
            case "nuevos":
                ordenados = conStock.ThenByDescending(p => p.FechaCreacion).ThenByDescending(p => p.Id);
                break;
            case "antiguos":
                ordenados = conStock.ThenBy(p => p.FechaCreacion).ThenBy(p => p.Id);
                break;
            case "nombre_asc":
                ordenados = conStock.ThenBy(p => p.Nombre ?? string.Empty);
                break;
            case "nombre_desc":
                ordenados = conStock.ThenByDescending(p => p.Nombre ?? string.Empty);
                break;
            case "precio_asc":
                ordenados = conStock.ThenBy(p => p.PrecioVenta);
                break;
            case "precio_desc":
                ordenados = conStock.ThenByDescending(p => p.PrecioVenta);
                break;
            default: // "relevancia": más vendidos, luego los de categorías más vendidas
                var vendidos = await _productoService.GetCantidadesVendidasAsync();
                var lista0 = filtrados.ToList();
                var porCategoria = todos
                    .GroupBy(p => p.CategoriaId)
                    .ToDictionary(g => g.Key, g => g.Sum(p => vendidos.GetValueOrDefault(p.Id)));
                ordenados = lista0
                    .OrderByDescending(p => p.Stock > 0)
                    .ThenByDescending(TieneFoto)
                    .ThenByDescending(p => vendidos.GetValueOrDefault(p.Id))
                    .ThenByDescending(p => porCategoria.GetValueOrDefault(p.CategoriaId))
                    .ThenBy(p => p.Nombre ?? string.Empty);
                break;
        }

        var lista = ordenados.ToList();

        var totalItems = lista.Count;
        var totalPaginas = (int)Math.Ceiling(totalItems / (double)porPagina);

        // Paginar
        var items = lista
            .Skip((pagina - 1) * porPagina)
            .Take(porPagina)
            .ToList();

        return Ok(new
        {
            items,
            totalItems,
            pagina,
            porPagina,
            totalPaginas,
            page = pagina,
            limit = porPagina,
            total = totalItems,
            totalPages = totalPaginas
        });
    }

    /// <summary>Obtiene un producto por Id (público).</summary>
    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(int id)
    {
        var producto = await _productoService.GetByIdAsync(id);
        if (producto == null) return NotFound(new { exito = false, mensaje = "No se encontró el recurso solicitado." });
        return Ok(producto);
    }

    /// <summary>Búsqueda rápida de productos (público).</summary>
    [HttpGet("buscar")]
    public async Task<IActionResult> Buscar([FromQuery] string termino)
    {
        var productos = await _productoService.BuscarAsync(termino);
        return Ok(productos);
    }

    /// <summary>Productos por categoría (público).</summary>
    [HttpGet("categoria/{categoriaId}")]
    public async Task<IActionResult> GetPorCategoria(int categoriaId)
    {
        var productos = await _productoService.GetPorCategoriaAsync(categoriaId);
        return Ok(productos);
    }

    /// <summary>Crea un nuevo producto (solo admin/empleado).</summary>
    [HttpPost]
    [Authorize(Policy = "SoloAdmin")]
    public async Task<IActionResult> Crear([FromBody] CrearProductoDto dto)
    {
        var usuarioId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        var producto = await _productoService.CrearAsync(dto, usuarioId);
        return CreatedAtAction(nameof(GetById), new { id = producto.Id }, producto);
    }

    /// <summary>Actualiza un producto (solo admin/empleado).</summary>
    [HttpPut("{id}")]
    [Authorize(Policy = "SoloAdmin")]
    public async Task<IActionResult> Actualizar(int id, [FromBody] ActualizarProductoDto dto)
    {
        var usuarioId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        var producto = await _productoService.ActualizarAsync(id, dto, usuarioId);
        return Ok(producto);
    }

    /// <summary>Desactiva un producto (soft delete, solo admin/empleado).</summary>
    [HttpDelete("{id}")]
    [Authorize(Policy = "SoloAdmin")]
    public async Task<IActionResult> Eliminar(int id)
    {
        var usuarioId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        await _productoService.EliminarAsync(id, usuarioId);
        return NoContent();
    }

    /// <summary>Ajusta el stock de un producto (solo admin/empleado).</summary>
    [HttpPatch("{id}/stock")]
    [Authorize(Policy = "SoloAdmin")]
    public async Task<IActionResult> AjustarStock(int id, [FromBody] AjustarStockDto dto)
    {
        var usuarioId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        await _productoService.AjustarStockAsync(id, dto.NuevoStock, usuarioId);
        return Ok(new { mensaje = "Stock actualizado correctamente." });
    }

    /// <summary>Actualiza el precio de venta de un producto (solo admin/empleado).</summary>
    [HttpPatch("{id}/precio")]
    [Authorize(Policy = "SoloAdmin")]
    public async Task<IActionResult> ActualizarPrecio(int id, [FromBody] ActualizarPrecioDto dto)
    {
        var usuarioId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        var producto = await _productoService.GetByIdAsync(id);
        if (producto == null) return NotFound(new { exito = false, mensaje = "No se encontró el recurso solicitado." });

        // Delegamos a ActualizarAsync con solo el precio modificado
        // Usamos ActualizarProductoDto con los datos actuales del producto
        var actualizarDto = new ActualizarProductoDto
        {
            CategoriaId = producto.CategoriaId,
            ProveedorId = producto.ProveedorId,
            Nombre = producto.Nombre,
            Marca = producto.Marca,
            CodigoBarra = producto.CodigoBarra,
            Variante = producto.Variante,
            Descripcion = producto.Descripcion,
            ImagenUrl = producto.ImagenUrl,
            Costo = producto.Costo,
            PrecioVenta = dto.NuevoPrecio,
            Descuento = producto.Descuento,
            Stock = producto.Stock,
        };
        await _productoService.ActualizarAsync(id, actualizarDto, usuarioId);
        return Ok(new { mensaje = "Precio actualizado correctamente." });
    }

    /// <summary>
    /// Sube una imagen de producto al servidor y devuelve la URL relativa.
    /// Acepta JPG, PNG, WebP y GIF. Máximo 5 MB.
    /// La imagen se guarda en wwwroot/imagenes/productos/.
    /// </summary>
    [HttpPost("imagen")]
    [Authorize(Policy = "SoloAdmin")]
    public async Task<IActionResult> SubirImagen(IFormFile archivo)
    {
        if (archivo == null || archivo.Length == 0)
            return BadRequest(new { mensaje = "No se recibió ningún archivo." });

        var ext = Path.GetExtension(archivo.FileName).ToLower();
        if (!_extensionesPermitidas.Contains(ext))
            return BadRequest(new { mensaje = "Formato no permitido. Use JPG, PNG, WebP o GIF." });

        if (archivo.Length > 5 * 1024 * 1024)
            return BadRequest(new { mensaje = "El archivo no puede superar los 5 MB." });

        // Ruta base: wwwroot del proyecto. Funciona en desarrollo y producción (Docker con volumen).
        var webRoot = _env.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
        var carpeta = Path.Combine(webRoot, "imagenes", "productos");
        Directory.CreateDirectory(carpeta);

        var nombreArchivo = $"{Guid.NewGuid()}{ext}";
        var rutaCompleta = Path.Combine(carpeta, nombreArchivo);

        using var stream = new FileStream(rutaCompleta, FileMode.Create);
        await archivo.CopyToAsync(stream);

        // Ruta relativa: el Vite proxy la sirve via /imagenes, en producción la sirve el servidor directamente
        return Ok(new { url = $"/imagenes/productos/{nombreArchivo}" });
    }
}
