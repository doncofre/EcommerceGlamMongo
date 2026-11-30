using Glam.Data.Entities;
using Glam.Data.Repositories.Interfaces;
using Glam.Services.DTOs.Productos;
using Glam.Services.Exceptions;
using Glam.Services.Interfaces;

namespace Glam.Services.Implementations;

public class CategoriaService : ICategoriaService
{
    private readonly IUnitOfWork _unitOfWork;

    public CategoriaService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<IEnumerable<CategoriaDto>> GetTodasAsync()
    {
        // Solo traemos las categorías raíz; cada una incluye sus subcategorías
        var categorias = await _unitOfWork.Categorias.GetCategoriasRaizAsync();
        return categorias.Select(Mapear);
    }

    public async Task<CategoriaDto?> GetByIdAsync(int id)
    {
        var categoria = await _unitOfWork.Categorias.GetByIdConSubcategoriasAsync(id);
        return categoria == null ? null : Mapear(categoria);
    }

    public async Task<CategoriaDto> CrearAsync(CrearCategoriaDto dto)
    {
        var categoria = new Categoria
        {
            Nombre = dto.Nombre.Trim(),
            Descripcion = Limpiar(dto.Descripcion),
            CategoriaPadreId = dto.CategoriaPadreId,
            Activo = true
        };

        await _unitOfWork.Categorias.AddAsync(categoria);
        await _unitOfWork.SaveChangesAsync();

        return Mapear(categoria);
    }

    public async Task<CategoriaDto> ActualizarAsync(int id, string nombre, string? descripcion)
    {
        var categoria = await _unitOfWork.Categorias.GetByIdAsync(id)
            ?? throw new NotFoundException("Categoría", id);

        categoria.Nombre = nombre.Trim();
        categoria.Descripcion = Limpiar(descripcion);
        _unitOfWork.Categorias.Update(categoria);
        await _unitOfWork.SaveChangesAsync();

        return Mapear(categoria);
    }

    public async Task EliminarAsync(int id)
    {
        var categoria = await _unitOfWork.Categorias.GetByIdAsync(id)
            ?? throw new NotFoundException("Categoría", id);

        // Verificar que no tenga productos activos usando el repositorio de Productos
        // (no podemos usar categoria.Productos porque no fue cargado con Include)
        var productosDeCategoria = await _unitOfWork.Productos.GetPorCategoriaAsync(id);
        if (productosDeCategoria.Any(p => p.Activo))
            throw new BusinessException("No se puede eliminar una categoría que tiene productos activos.");

        // Soft delete
        categoria.Activo = false;
        _unitOfWork.Categorias.Update(categoria);
        await _unitOfWork.SaveChangesAsync();
    }

    // Mapeo manual de entidad a DTO (recursivo para subcategorías)
    /// <summary>Texto vacío o solo espacios se guarda como null.</summary>
    private static string? Limpiar(string? texto) =>
        string.IsNullOrWhiteSpace(texto) ? null : texto.Trim();

    private static CategoriaDto Mapear(Categoria c) => new()
    {
        Id = c.Id,
        Nombre = c.Nombre,
        Descripcion = c.Descripcion,
        CategoriaPadreId = c.CategoriaPadreId,
        Activo = c.Activo,
        Subcategorias = c.Subcategorias.Select(Mapear).ToList()
    };
}
