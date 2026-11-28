using System.Text.Json;
using System.Text.Json.Serialization;

namespace Glam.API.Converters;

/// <summary>
/// Converter de System.Text.Json que asegura que todos los DateTime
/// se serialicen con el sufijo 'Z' (UTC).
///
/// El problema: EF Core lee DateTime de SQL Server con Kind=Unspecified,
/// lo que hace que System.Text.Json los serialice sin 'Z'.
/// El frontend los interpreta entonces como hora local (Argentina UTC-3)
/// en vez de UTC, mostrando la hora 3 horas adelantada.
///
/// La solución: este converter fuerza Kind=Utc antes de serializar,
/// lo que agrega el 'Z' al output JSON.
/// </summary>
public class UtcDateTimeConverter : JsonConverter<DateTime>
{
    public override DateTime Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        // Al leer, preservar el valor como UTC
        var dt = reader.GetDateTime();
        return DateTime.SpecifyKind(dt, DateTimeKind.Utc);
    }

    public override void Write(Utf8JsonWriter writer, DateTime value, JsonSerializerOptions options)
    {
        // Forzar Kind=Utc para que el serializer agregue 'Z'
        writer.WriteStringValue(DateTime.SpecifyKind(value, DateTimeKind.Utc));
    }
}
