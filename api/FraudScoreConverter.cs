using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Api;

internal sealed class FraudScoreConverter : JsonConverter<float>
{
    public override void Write(Utf8JsonWriter writer, float value, JsonSerializerOptions options)
    {
        Span<byte> buf = stackalloc byte[8];
        value.TryFormat(buf, out int len, "0.0", CultureInfo.InvariantCulture);
        writer.WriteRawValue(buf[..len], skipInputValidation: true);
    }

    public override float Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        => reader.GetSingle();
}
