using Glam.Data.Entities;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Conventions;
using MongoDB.Bson.Serialization.Serializers;

namespace Glam.Data.Context;

/// <summary>
/// Define cómo se guardan las entidades en MongoDB (equivalente a las Configurations de EF Core).
///
/// Reglas:
/// - Las propiedades de navegación (Usuario, Categoria, Pagos, etc.) NO se guardan:
///   cada entidad vive en su propia colección y se relaciona por Id (igual que en SQL).
/// - Excepción: los detalles de venta, los detalles de compra y los videos de un curso
///   se guardan EMBEBIDOS dentro del documento padre (modelo documental: siempre se leen juntos).
/// - Los decimales se guardan como Decimal128 (precisión exacta para importes).
/// - Las fechas se guardan siempre en UTC.
/// </summary>
public static class BsonMappings
{
    private static int _registrado;

    /// <summary>Colecciones hijas que se guardan dentro del documento padre.</summary>
    private static readonly HashSet<(Type Tipo, string Propiedad)> Embebidas = new()
    {
        (typeof(Venta),  nameof(Venta.Detalles)),
        (typeof(Compra), nameof(Compra.Detalles)),
        (typeof(Curso),  nameof(Curso.Videos)),
    };

    private const string NamespaceEntidades = "Glam.Data.Entities";

    public static void Registrar()
    {
        // Se registra una sola vez por proceso (los class maps son globales en el driver)
        if (Interlocked.Exchange(ref _registrado, 1) == 1) return;

        BsonSerializer.TryRegisterSerializer(typeof(decimal), new DecimalSerializer(BsonType.Decimal128));
        BsonSerializer.TryRegisterSerializer(typeof(decimal?),
            new NullableSerializer<decimal>(new DecimalSerializer(BsonType.Decimal128)));
        BsonSerializer.TryRegisterSerializer(typeof(DateTime), new UtcDateTimeSerializer());
        BsonSerializer.TryRegisterSerializer(typeof(DateTime?),
            new NullableSerializer<DateTime>(new UtcDateTimeSerializer()));

        // - Campos en camelCase (convención habitual en MongoDB): FechaVenta → fechaVenta
        // - Tolerar campos extra en los documentos (permite agregar/quitar propiedades sin migraciones)
        var pack = new ConventionPack
        {
            new CamelCaseElementNameConvention(),
            new IgnoreExtraElementsConvention(true)
        };
        ConventionRegistry.Register("GlamConventions", pack, t => t.Namespace == NamespaceEntidades);

        var tiposEntidad = typeof(Venta).Assembly.GetTypes()
            .Where(t => t.Namespace == NamespaceEntidades && t.IsClass && !t.IsAbstract);

        foreach (var tipo in tiposEntidad)
        {
            var cm = new BsonClassMap(tipo);
            cm.AutoMap();

            if (tipo == typeof(ConfiguracionSistema))
                cm.MapIdMember(tipo.GetProperty(nameof(ConfiguracionSistema.Clave))!);

            foreach (var miembro in cm.DeclaredMemberMaps.ToList())
            {
                if (EsNavegacion(miembro.MemberType) && !Embebidas.Contains((tipo, miembro.MemberName)))
                    cm.UnmapMember(miembro.MemberInfo);
            }

            // El Id numérico lo asigna GlamDbContext antes de insertar: nunca se omite
            cm.IdMemberMap?.SetIgnoreIfDefault(false);

            BsonClassMap.RegisterClassMap(cm);
        }
    }

    /// <summary>True si el tipo es una entidad o una colección de entidades (navegación).</summary>
    private static bool EsNavegacion(Type tipo)
    {
        if (EsEntidad(tipo)) return true;
        if (tipo == typeof(string) || !typeof(System.Collections.IEnumerable).IsAssignableFrom(tipo)) return false;
        var elemento = tipo.IsGenericType ? tipo.GetGenericArguments().FirstOrDefault() : null;
        return elemento != null && EsEntidad(elemento);
    }

    private static bool EsEntidad(Type tipo) => tipo.IsClass && tipo.Namespace == NamespaceEntidades;
}

/// <summary>
/// Serializa DateTime siempre en UTC. Las fechas con Kind=Unspecified (ej: "2026-05-01"
/// recibido en un DTO) se toman como UTC tal cual, sin convertirlas desde la hora local
/// del servidor. Así se comporta igual que la columna datetime2 de SQL Server.
/// </summary>
public sealed class UtcDateTimeSerializer : StructSerializerBase<DateTime>
{
    private static readonly DateTimeSerializer Interno = new(DateTimeKind.Utc);

    public override DateTime Deserialize(BsonDeserializationContext context, BsonDeserializationArgs args)
        => Interno.Deserialize(context, args);

    public override void Serialize(BsonSerializationContext context, BsonSerializationArgs args, DateTime value)
    {
        if (value.Kind == DateTimeKind.Unspecified)
            value = DateTime.SpecifyKind(value, DateTimeKind.Utc);
        Interno.Serialize(context, args, value);
    }
}
