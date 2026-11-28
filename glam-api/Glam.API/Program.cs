using Glam.API;
using Glam.API.Middleware;
using Glam.ExternalServices.Email;
using Glam.ExternalServices.MercadoPago;
using Glam.Security.Extensions;
using Glam.Services.Extensions;

var builder = WebApplication.CreateBuilder(args);

// =========================================
// REGISTRO DE SERVICIOS
// =========================================

// Controladores con JSON camelCase para que el frontend TypeScript reciba los nombres correctos
// (id, fechaVenta, total, etc. en lugar de Id, FechaVenta, Total, etc.)
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
        // Aceptar tanto camelCase como PascalCase en los request bodies
        options.JsonSerializerOptions.PropertyNameCaseInsensitive = true;
        // Serializar DateTime siempre con sufijo 'Z' (UTC) para que el frontend las interprete correctamente.
        // MongoDB guarda las fechas en UTC; este converter garantiza el sufijo 'Z' en todas las respuestas.
        options.JsonSerializerOptions.Converters.Add(new Glam.API.Converters.UtcDateTimeConverter());
    })
    .ConfigureApiBehaviorOptions(options =>
    {
        // Errores de validación (DataAnnotations de los DTOs) → 400 con el mismo formato
        // que el resto de los errores: { mensaje, errores: { campo: [..] } }
        options.InvalidModelStateResponseFactory = ctx =>
        {
            var errores = ctx.ModelState
                .Where(e => e.Value?.Errors.Count > 0)
                .ToDictionary(
                    e => System.Text.Json.JsonNamingPolicy.CamelCase.ConvertName(e.Key.Replace("$.", "")),
                    e => e.Value!.Errors.Select(x =>
                        string.IsNullOrWhiteSpace(x.ErrorMessage) ? "Valor inválido." : x.ErrorMessage).ToArray());
            var mensaje = string.Join(" ", errores.Values.SelectMany(v => v).Distinct());
            return new Microsoft.AspNetCore.Mvc.BadRequestObjectResult(new
            {
                exito = false,
                mensaje,
                errores
            });
        };
    });

// Documentación Swagger (disponible en /api/docs, en formato Swagger 2.0)
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new() { Title = "Glam API", Version = "v1" });

    // Habilitar autenticación JWT en Swagger
    options.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.Http,
        Scheme = "Bearer",
        BearerFormat = "JWT",
        In = Microsoft.OpenApi.Models.ParameterLocation.Header,
        Description = "Ingresar el token JWT. Ejemplo: Bearer {tu_token}"
    });
    options.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
    {
        {
            new Microsoft.OpenApi.Models.OpenApiSecurityScheme
            {
                Reference = new Microsoft.OpenApi.Models.OpenApiReference
                {
                    Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

// CORS: permitir solicitudes desde el frontend y la app mobile
builder.Services.AddCors(options =>
{
    options.AddPolicy("GlamPolicy", policy =>
    {
        policy
            .WithOrigins(
                builder.Configuration.GetSection("AllowedOrigins").Get<string[]>()
                    ?? ["http://localhost:3000", "http://localhost:5173"])
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});

// Detrás de un proxy (Render, Railway, nginx) la IP real y el esquema https vienen en
// X-Forwarded-For / X-Forwarded-Proto. Se usan para el rate limiting por IP.
builder.Services.Configure<Microsoft.AspNetCore.Builder.ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedFor
                             | Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedProto;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});

// Servicios de negocio, repositorios y contexto de MongoDB
builder.Services.AddServiciosGlam(builder.Configuration);

// Servicios externos (MercadoPago, SendGrid, etc.)
builder.Services.AddScoped<IMercadoPagoService, MercadoPagoService>();
builder.Services.AddScoped<IEmailService, SendGridEmailService>();

// Seguridad: JWT, autorización y rate limiting
builder.Services.AddSeguridadGlam(builder.Configuration);

// =========================================
// CONSTRUCCIÓN DE LA APLICACIÓN
// =========================================

var app = builder.Build();

app.UseForwardedHeaders();

// Middleware de errores (debe ir PRIMERO para capturar todos los errores)
app.UseMiddleware<ErrorHandlingMiddleware>();

// Swagger 2.0 en /api/docs (todos los entornos)
//   UI:   /api/docs
//   JSON: /api/docs/v1/swagger.json
app.UseSwagger(options =>
{
    options.RouteTemplate = "api/docs/{documentName}/swagger.json";
    options.SerializeAsV2 = true;
});
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/api/docs/v1/swagger.json", "Glam API v1");
    options.RoutePrefix = "api/docs";
});

// HTTPS: solo en producción.
// En desarrollo el proxy de Vite usa HTTP (puerto 50742). Si dejamos la redirección,
// el browser recibe un 301 y empieza a llamar directamente a HTTPS (50741),
// saltando el proxy y rompiendo CORS y autenticación.
if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}

// Archivos estáticos (imágenes subidas: wwwroot/imagenes/...)
// En producción/Docker se monta wwwroot como volumen para persistencia
app.UseStaticFiles();

// CORS (debe ir antes de autenticación)
app.UseCors("GlamPolicy");

// Seguridad: rate limiting, autenticación y autorización
app.UseSeguridadGlam();

// Rutas de controladores
app.MapControllers();

// Health check para la plataforma de deploy
app.MapGet("/api/health", () => Results.Ok(new { estado = "ok" })).AllowAnonymous();

// =========================================
// FRONTEND (React) servido por la misma API
// En el deploy de un solo servicio (Dockerfile de la raíz) el build de Vite se copia a
// wwwroot. Cualquier ruta que no sea /api ni un archivo devuelve index.html (SPA).
// Las rutas /api inexistentes devuelven 404 en JSON.
// =========================================
var indexHtml = Path.Combine(app.Environment.WebRootPath ?? Path.Combine(app.Environment.ContentRootPath, "wwwroot"), "index.html");
app.MapFallback(async context =>
{
    var ruta = context.Request.Path;
    if (ruta.StartsWithSegments("/api") || Path.HasExtension(ruta.Value) || !File.Exists(indexHtml))
    {
        context.Response.StatusCode = StatusCodes.Status404NotFound;
        await context.Response.WriteAsJsonAsync(new { exito = false, mensaje = "Recurso no encontrado." });
        return;
    }
    context.Response.ContentType = "text/html; charset=utf-8";
    await context.Response.SendFileAsync(indexHtml);
});

// =========================================
// INICIALIZACIÓN DE BASE DE DATOS (MongoDB)
// Se ejecuta en TODOS los entornos (desarrollo y producción).
// MongoInitializer es idempotente: crea colecciones, índices y datos de referencia
// solo si faltan, y sincroniza los contadores de Ids. No hace falta migrar nada.
// =========================================
await Glam.Data.Context.MongoInitializer.InicializarAsync(
    app.Services.GetRequiredService<Glam.Data.Context.GlamMongoClient>());

// Datos de ejemplo (productos, categorías, usuarios de prueba, cursos, ventas).
// Siempre en desarrollo; en producción solo si SembrarDatosDeEjemplo = true
// (lo pide la consigna: el deploy tiene que tener datos). Solo inserta si la base está vacía.
if (app.Environment.IsDevelopment() || app.Configuration.GetValue<bool>("SembrarDatosDeEjemplo"))
{
    using var scope = app.Services.CreateScope();
    var context = scope.ServiceProvider.GetRequiredService<Glam.Data.Context.GlamDbContext>();
    await DataSeeder.SeedAsync(context);
}

app.Run();
