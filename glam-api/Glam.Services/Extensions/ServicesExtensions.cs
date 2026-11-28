using Glam.Data.Context;
using Glam.Data.Repositories.Implementations;
using Glam.Data.Repositories.Interfaces;
using Glam.Services.Implementations;
using Glam.Services.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Glam.Services.Extensions;

/// <summary>
/// Registra todos los servicios y repositorios en el contenedor de dependencias.
/// Se llama una vez en Program.cs: builder.Services.AddServiciosGlam(builder.Configuration);
/// </summary>
public static class ServicesExtensions
{
    public static IServiceCollection AddServiciosGlam(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Conexión a MongoDB: una sola instancia para toda la app (el driver maneja el pool)
        services.AddSingleton(_ => new GlamMongoClient(
            configuration.GetConnectionString("MongoDb") ?? string.Empty,
            configuration["MongoDb:DatabaseName"]));

        // Contexto por request (seguimiento de cambios + SaveChangesAsync), igual que el DbContext
        services.AddScoped<GlamDbContext>();

        // Unit of Work (y por ende todos los repositorios)
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        // Servicios de negocio
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IProductoService, ProductoService>();
        services.AddScoped<IVentaService, VentaService>();
        services.AddScoped<IDescuentoService, DescuentoService>();
        services.AddScoped<ICursoService, CursoService>();
        services.AddScoped<ICompraService, CompraService>();
        services.AddScoped<IUsuarioService, UsuarioService>();
        services.AddScoped<IReporteService, ReporteService>();
        services.AddScoped<ICategoriaService, CategoriaService>();

        return services;
    }
}
