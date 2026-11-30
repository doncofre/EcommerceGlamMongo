using Microsoft.AspNetCore.Authorization;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace Glam.API.Swagger;

/// <summary>
/// Marca con candado (JWT) solo los endpoints que requieren autenticación y les agrega
/// las respuestas 401 (sin sesión) y 403 (sin permisos, cuando exige una política/rol).
/// Los endpoints públicos quedan sin candado.
/// </summary>
public class SeguridadOperationFilter : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        var metadata = context.ApiDescription.ActionDescriptor.EndpointMetadata;

        if (metadata.OfType<IAllowAnonymous>().Any()) return;

        var autorizaciones = metadata.OfType<IAuthorizeData>().ToList();
        if (autorizaciones.Count == 0) return;

        operation.Security = new List<OpenApiSecurityRequirement>
        {
            new()
            {
                {
                    new OpenApiSecurityScheme
                    {
                        Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
                    },
                    Array.Empty<string>()
                }
            }
        };

        var error = context.SchemaGenerator.GenerateSchema(typeof(ErrorResponse), context.SchemaRepository);

        operation.Responses.TryAdd("401", new OpenApiResponse
        {
            Description = "No autenticado: falta el token JWT o expiró.",
            Content = { ["application/json"] = new OpenApiMediaType { Schema = error } }
        });

        if (autorizaciones.Any(a => !string.IsNullOrEmpty(a.Policy) || !string.IsNullOrEmpty(a.Roles)))
        {
            var politicas = string.Join(", ", autorizaciones
                .Select(a => a.Policy ?? a.Roles)
                .Where(p => !string.IsNullOrEmpty(p))
                .Distinct());

            operation.Responses.TryAdd("403", new OpenApiResponse
            {
                Description = $"Sin permisos: requiere {politicas} (rol admin).",
                Content = { ["application/json"] = new OpenApiMediaType { Schema = error } }
            });
        }
    }
}
