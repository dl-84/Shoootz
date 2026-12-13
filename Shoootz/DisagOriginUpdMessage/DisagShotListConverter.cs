using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Shoootz.DisagOriginUpdMessage;

public class DisagShotListConverter : JsonConverter<List<DisagShotDto?>>
{
    public override List<DisagShotDto?>? Read(
        ref Utf8JsonReader reader,
        Type typeToConvert,
        JsonSerializerOptions options
    )
    {
        if (reader.TokenType == JsonTokenType.Null)
        {
            return null;
        }

        List<DisagShotDto?> result = [];

        using JsonDocument document = JsonDocument.ParseValue(ref reader);

        foreach (JsonElement element in document.RootElement.EnumerateArray())
        {
            result.Add(ReadElement(element, options));
        }

        return result;
    }

    public override void Write(Utf8JsonWriter writer, List<DisagShotDto?>? value, JsonSerializerOptions options) =>
        throw new NotSupportedException("Not implemented");

    private static DisagShotDto? ReadElement(JsonElement element, JsonSerializerOptions options)
    {
        string? typeName = element.TryGetProperty("ObjectType", out JsonElement objectTypeElement)
            ? objectTypeElement.GetString()
            : null;

        return string.Equals(typeName, "Shot", StringComparison.OrdinalIgnoreCase)
            ? element.Deserialize<DisagShotDto>(options)
            : null;
    }
}
