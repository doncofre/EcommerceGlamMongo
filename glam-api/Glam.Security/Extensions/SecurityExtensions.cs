using System.Text;
using Glam.Security.Google;
using Glam.Security.JWT;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Http;

namespace Glam.Security.Extensions;

/// <summary>
/// Métodos de extensión para registrar toda la configuración de seguridad en Program.cs.
/// Centraliza la seguridad en un solo lugar para mantener Program.cs limpio.
/// </summary>
public static class SecurityExtensions
{
    /// <summary>
    /// Registra autenticación JWT, autorización y rate limiting.
    /// Se llama una vez en Program.cs: builder.Services.AddSeguridadGlam(builder.Configuration);
    /// </summary>
    public static IServiceCollection AddSeguridadGlam(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Leer configuración JWT desde appsettings.json
        var jwtSettings = configuration.GetSection("JwtSettings");
        services.Configure<JwtSettings>(jwtSettings);

        var secretKey = jwtSettings["Secret"]
            ?? throw new InvalidOperationException("JWT Secret no configurado.");

        // Registrar el servicio JWT para inyección de dependencias
        services.AddScoped<IJwtService, JwtService>();

        // Login con Google (singleton: cachea las claves públicas de Google)
        services.AddSingleton<IGoogleTokenValidator, GoogleTokenValidator>();

        // Configurar autenticación con JWT Bearer
        services.AddAuthentication(options =>
        {
            options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
            options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
        })
        .AddJwtBearer(options =>
        {
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                ValidIssuer = jwtSettings["Issuer"],
                ValidAudience = jwtSettings["Audience"],
                IssuerSigningKey = new SymmetricSecurityKey(
                    Encoding.UTF8.GetBytes(secretKey)),
                ClockSkew = TimeSpan.Zero
            };
        });

        // Configurar autorización con políticas por rol
        services.AddAuthorization(options =>
        {
            options.AddPolicy("SoloAdmin", policy =>
                policy.RequireRole(Glam.Data.Entities.Roles.Admin));

            options.AddPolicy("UsuarioRegistrado", policy =>
                policy.RequireAuthenticatedUser());
        });

        // Rate Limiting: limita la cantidad de requests para proteger contra DDoS
        services.AddRateLimiter(options =>
        {
            // Límite global: 100 requests por minuto por IP
            options.GlobalLimiter = PartitionedRateLimiter.Create<Microsoft.AspNetCore.Http.HttpContext, string>(context =>
            {
                var ip = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
                return RateLimitPartition.GetFixedWindowLimiter(ip, _ =>
                    new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 100,
                        Window = TimeSpan.FromMinutes(1),
                        QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                        QueueLimit = 0
                    });
            });

            // Límite más estricto para el endpoint de login (evitar ataques de fuerza bruta):
            // 10 intentos por minuto por IP
            options.AddPolicy("login", context =>
            {
                var ip = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
                return RateLimitPartition.GetFixedWindowLimiter(ip, _ =>
                    new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 10,
                        Window = TimeSpan.FromMinutes(1),
                        QueueLimit = 0
                    });
            });

            options.OnRejected = async (context, cancellationToken) =>
            {
                context.HttpContext.Response.StatusCode = 429; // Too Many Requests
                context.HttpContext.Response.ContentType = "application/json";
                await context.HttpContext.Response.WriteAsync(
                    "{\"exito\":false,\"mensaje\":\"Demasiadas solicitudes. Por favor, espere un momento.\"}",
                    cancellationToken);
            };
        });

        return services;
    }

    /// <summary>
    /// Activa el middleware de autenticación, autorización y rate limiting en el pipeline.
    /// Se llama en Program.cs después de app.Build().
    /// </summary>
    public static WebApplication UseSeguridadGlam(this WebApplication app)
    {
        app.UseRateLimiter();
        app.UseAuthentication();
        app.UseAuthorization();

        return app;
    }
}
