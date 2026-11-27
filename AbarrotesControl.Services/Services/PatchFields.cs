using System.Text.Json;
using AbarrotesControl.Core.Exceptions;

namespace AbarrotesControl.Services.Services;

public static class PatchFields
{
    public static T Value<T>(JsonElement field, T current, string name, bool nullable = false)
    {
        if (field.ValueKind == JsonValueKind.Undefined) return current;
        if (field.ValueKind == JsonValueKind.Null && !nullable)
            throw new BusinessException($"El campo {name} no admite null.");
        try { return field.Deserialize<T>()!; }
        catch (JsonException) { throw new BusinessException($"El campo {name} tiene un formato inválido."); }
    }
}
