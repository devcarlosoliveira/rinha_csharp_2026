using System.Collections.Frozen;
using System.IO.Compression;
using System.Text.Json;

namespace Api;

internal static class Loader
{
    public static NormalizationConstants LoadNorm(string path)
    {
        using var fs = File.OpenRead(path);
        return JsonSerializer.Deserialize(fs, AppJsonContext.Default.NormalizationConstants)!;
    }

    public static FrozenDictionary<string, float> LoadMcc(string path)
    {
        using var fs = File.OpenRead(path);
        var dict = JsonSerializer.Deserialize(fs, AppJsonContext.Default.DictionaryStringSingle)
            ?? throw new InvalidOperationException("Failed to deserialize MCC file");
        return dict.ToFrozenDictionary();
    }

    public static RefDB LoadRefs(string path)
    {
        using var fs = File.OpenRead(path);
        using var gz = new GZipStream(fs, CompressionMode.Decompress);

        var records = JsonSerializer.Deserialize(gz, AppJsonContext.Default.ReferenceRecordArray)!;

        int n = records.Length;
        var vectors = new float[n * 16];
        var isFraud = new bool[n];

        for (int i = 0; i < n; i++)
        {
            var src = records[i].Vector;
            int offset = i * 16;
            for (int d = 0; d < 14; d++)
                vectors[offset + d] = src[d];
            // v[14] e v[15] = 0 (padding SIMD, default do array)
            isFraud[i] = records[i].Label == "fraud";
        }

        return new RefDB(vectors, isFraud, n);
    }
}
