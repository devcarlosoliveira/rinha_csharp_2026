using System.Collections.Frozen;
using System.Text.Json.Serialization;

namespace Api;

internal sealed record Transaction(
    float Amount,
    int Installments,
    string RequestedAt);

internal sealed record Customer(
    float AvgAmount,
    int TxCount24h,
    string[] KnownMerchants);

internal sealed record Merchant(
    string Id,
    string Mcc,
    float AvgAmount);

internal sealed record Terminal(
    bool IsOnline,
    bool CardPresent,
    float KmFromHome);

internal sealed record LastTransaction(
    string Timestamp,
    float KmFromCurrent);

internal sealed record FraudScoreRequest(
    string Id,
    Transaction Transaction,
    Customer Customer,
    Merchant Merchant,
    Terminal Terminal,
    LastTransaction? LastTransaction);

internal sealed record FraudScoreResponse(
    bool Approved,
    [property: JsonConverter(typeof(FraudScoreConverter))] float FraudScore);

internal sealed record ReferenceRecord(float[] Vector, string Label);

internal sealed record NormalizationConstants(
    float MaxAmount,
    float MaxInstallments,
    float AmountVsAvgRatio,
    float MaxMinutes,
    float MaxKm,
    float MaxTxCount24h,
    float MaxMerchantAvgAmount);

internal sealed class RefDB
{
    public readonly float[] Vectors;  // Count * 16 floats (14 dims + 2 padding)
    public readonly bool[]  IsFraud;  // Count bools
    public readonly int     Count;

    public RefDB(float[] vectors, bool[] isFraud, int count)
    {
        Vectors = vectors;
        IsFraud = isFraud;
        Count   = count;
    }
}

[JsonSerializable(typeof(FraudScoreRequest))]
[JsonSerializable(typeof(FraudScoreResponse))]
[JsonSerializable(typeof(ReferenceRecord[]))]
[JsonSerializable(typeof(NormalizationConstants))]
[JsonSerializable(typeof(Dictionary<string, float>))]
[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.SnakeCaseLower,
    GenerationMode = JsonSourceGenerationMode.Metadata | JsonSourceGenerationMode.Serialization)]
internal partial class AppJsonContext : JsonSerializerContext { }
