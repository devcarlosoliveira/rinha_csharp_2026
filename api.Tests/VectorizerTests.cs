using System.Collections.Frozen;
using Api;
using Xunit;

namespace Api.Tests;

public class VectorizerTests
{
    // Constantes de normalização do normalization.json
    private static readonly NormalizationConstants Norm = new(
        MaxAmount: 10000f,
        MaxInstallments: 12f,
        AmountVsAvgRatio: 10f,
        MaxMinutes: 1440f,
        MaxKm: 1000f,
        MaxTxCount24h: 20f,
        MaxMerchantAvgAmount: 10000f);

    // mcc_risk.json completo
    private static readonly FrozenDictionary<string, float> Mcc =
        new Dictionary<string, float>
        {
            ["5411"] = 0.15f, ["5812"] = 0.30f, ["5912"] = 0.20f,
            ["5944"] = 0.45f, ["7801"] = 0.80f, ["7802"] = 0.75f,
            ["7995"] = 0.85f, ["4511"] = 0.35f, ["5311"] = 0.25f,
            ["5999"] = 0.50f
        }.ToFrozenDictionary();

    private const float Delta = 0.0001f;

    // ── Spec exemplo legítimo (tx-1329056812) ─────────────────────────
    // Vetor esperado (14 dims): [0.0041, 0.1667, 0.05, 0.7826, 0.3333, -1, -1, 0.0292, 0.15, 0, 1, 0, 0.15, 0.006]

    private static readonly FraudScoreRequest LegitRequest = new(
        Id: "tx-1329056812",
        Transaction: new(Amount: 41.12f, Installments: 2, RequestedAt: "2026-03-11T18:45:53Z"),
        Customer: new(AvgAmount: 82.24f, TxCount24h: 3, KnownMerchants: ["MERC-003", "MERC-016"]),
        Merchant: new(Id: "MERC-016", Mcc: "5411", AvgAmount: 60.25f),
        Terminal: new(IsOnline: false, CardPresent: true, KmFromHome: 29.23f),
        LastTransaction: null);

    [Fact]
    public void Vectorize_LegitTransaction_CorrectAmount()
    {
        Span<float> v = stackalloc float[16];
        Vectorizer.Vectorize(LegitRequest, Norm, Mcc, v);
        Assert.Equal(0.004112f, v[0], Delta);
    }

    [Fact]
    public void Vectorize_LegitTransaction_CorrectInstallments()
    {
        Span<float> v = stackalloc float[16];
        Vectorizer.Vectorize(LegitRequest, Norm, Mcc, v);
        Assert.Equal(2f / 12f, v[1], Delta);  // 0.1667
    }

    [Fact]
    public void Vectorize_LegitTransaction_CorrectAmountVsAvg()
    {
        Span<float> v = stackalloc float[16];
        Vectorizer.Vectorize(LegitRequest, Norm, Mcc, v);
        Assert.Equal(0.05f, v[2], Delta);  // (41.12/82.24)/10 = 0.5/10 = 0.05
    }

    [Fact]
    public void Vectorize_LegitTransaction_CorrectHourOfDay()
    {
        Span<float> v = stackalloc float[16];
        Vectorizer.Vectorize(LegitRequest, Norm, Mcc, v);
        Assert.Equal(18f / 23f, v[3], Delta);  // hora 18 UTC
    }

    [Fact]
    public void Vectorize_LegitTransaction_CorrectDayOfWeek()
    {
        // 2026-03-11 é quarta-feira. .NET DayOfWeek.Wednesday = 3. SpecDayOfWeek = (3+6)%7 = 2.
        Span<float> v = stackalloc float[16];
        Vectorizer.Vectorize(LegitRequest, Norm, Mcc, v);
        Assert.Equal(2f / 6f, v[4], Delta);  // 0.3333
    }

    [Fact]
    public void Vectorize_NullLastTransaction_SentinelMinus1()
    {
        // ARMADILHA: null → -1, não 0
        Span<float> v = stackalloc float[16];
        Vectorizer.Vectorize(LegitRequest, Norm, Mcc, v);
        Assert.Equal(-1f, v[5]);
        Assert.Equal(-1f, v[6]);
    }

    [Fact]
    public void Vectorize_LegitTransaction_CorrectKmFromHome()
    {
        Span<float> v = stackalloc float[16];
        Vectorizer.Vectorize(LegitRequest, Norm, Mcc, v);
        Assert.Equal(29.23f / 1000f, v[7], Delta);  // 0.02923
    }

    [Fact]
    public void Vectorize_LegitTransaction_CorrectTxCount24h()
    {
        Span<float> v = stackalloc float[16];
        Vectorizer.Vectorize(LegitRequest, Norm, Mcc, v);
        Assert.Equal(3f / 20f, v[8], Delta);  // 0.15
    }

    [Fact]
    public void Vectorize_LegitTransaction_IsOnlineFalse()
    {
        Span<float> v = stackalloc float[16];
        Vectorizer.Vectorize(LegitRequest, Norm, Mcc, v);
        Assert.Equal(0f, v[9]);
    }

    [Fact]
    public void Vectorize_LegitTransaction_CardPresentTrue()
    {
        Span<float> v = stackalloc float[16];
        Vectorizer.Vectorize(LegitRequest, Norm, Mcc, v);
        Assert.Equal(1f, v[10]);
    }

    [Fact]
    public void Vectorize_KnownMerchant_UnknownMerchantIs0()
    {
        // ARMADILHA: lógica invertida. MERC-016 está em known_merchants → 0 (não 1)
        Span<float> v = stackalloc float[16];
        Vectorizer.Vectorize(LegitRequest, Norm, Mcc, v);
        Assert.Equal(0f, v[11]);
    }

    [Fact]
    public void Vectorize_UnknownMerchant_UnknownMerchantIs1()
    {
        // Merchant não está em known_merchants → 1
        var req = LegitRequest with {
            Merchant = new("MERC-999", "5411", 60.25f)
        };
        Span<float> v = stackalloc float[16];
        Vectorizer.Vectorize(req, Norm, Mcc, v);
        Assert.Equal(1f, v[11]);
    }

    [Fact]
    public void Vectorize_LegitTransaction_MccRisk5411()
    {
        Span<float> v = stackalloc float[16];
        Vectorizer.Vectorize(LegitRequest, Norm, Mcc, v);
        Assert.Equal(0.15f, v[12]);  // mcc 5411
    }

    [Fact]
    public void Vectorize_UnknownMcc_DefaultRisk05()
    {
        // ARMADILHA: MCC ausente → 0.5, não 0
        var req = LegitRequest with {
            Merchant = new("MERC-016", "9999", 60.25f)
        };
        Span<float> v = stackalloc float[16];
        Vectorizer.Vectorize(req, Norm, Mcc, v);
        Assert.Equal(0.5f, v[12]);
    }

    [Fact]
    public void Vectorize_LegitTransaction_MerchantAvgAmount()
    {
        Span<float> v = stackalloc float[16];
        Vectorizer.Vectorize(LegitRequest, Norm, Mcc, v);
        Assert.Equal(60.25f / 10000f, v[13], Delta);  // 0.006025
    }

    [Fact]
    public void Vectorize_LegitTransaction_PaddingZeros()
    {
        Span<float> v = stackalloc float[16];
        Vectorizer.Vectorize(LegitRequest, Norm, Mcc, v);
        Assert.Equal(0f, v[14]);
        Assert.Equal(0f, v[15]);
    }

    // ── Spec exemplo fraudulento (tx-3330991687) ──────────────────────
    // Vetor esperado: [0.9506, 0.8333, 1.0, 0.2174, 0.8333, -1, -1, 0.9523, 1.0, 0, 1, 1, 0.75, 0.0055]

    private static readonly FraudScoreRequest FraudRequest = new(
        Id: "tx-3330991687",
        Transaction: new(Amount: 9505.97f, Installments: 10, RequestedAt: "2026-03-14T05:15:12Z"),
        Customer: new(AvgAmount: 81.28f, TxCount24h: 20, KnownMerchants: ["MERC-008", "MERC-007", "MERC-005"]),
        Merchant: new(Id: "MERC-068", Mcc: "7802", AvgAmount: 54.86f),
        Terminal: new(IsOnline: false, CardPresent: true, KmFromHome: 952.27f),
        LastTransaction: null);

    [Fact]
    public void Vectorize_FraudTransaction_FullVector()
    {
        Span<float> v = stackalloc float[16];
        Vectorizer.Vectorize(FraudRequest, Norm, Mcc, v);

        Assert.Equal(9505.97f / 10000f, v[0], Delta);  // 0.9506
        Assert.Equal(10f / 12f,         v[1], Delta);  // 0.8333
        Assert.Equal(1.0f,              v[2], Delta);  // clamped: (9505.97/81.28)/10 = 11.7 → 1.0
        Assert.Equal(5f / 23f,          v[3], Delta);  // hora 5 UTC → 0.2174
        Assert.Equal(5f / 6f,           v[4], Delta);  // 2026-03-14 sábado, (6+6)%7=5 → 0.8333
        Assert.Equal(-1f,               v[5]);         // null last_transaction
        Assert.Equal(-1f,               v[6]);
        Assert.Equal(952.27f / 1000f,   v[7], Delta);  // 0.9523
        Assert.Equal(1.0f,              v[8], Delta);  // 20/20 = 1.0
        Assert.Equal(0f,                v[9]);          // is_online: false
        Assert.Equal(1f,                v[10]);         // card_present: true
        Assert.Equal(1f,                v[11]);         // MERC-068 não está em known_merchants
        Assert.Equal(0.75f,             v[12]);         // mcc 7802
        Assert.Equal(54.86f / 10000f,   v[13], Delta); // 0.005486
    }

    // ── day_of_week: todos os 7 dias ──────────────────────────────────

    [Theory]
    [InlineData("2026-03-09T12:00:00Z", 0f / 6f)]  // segunda → 0
    [InlineData("2026-03-10T12:00:00Z", 1f / 6f)]  // terça → 1
    [InlineData("2026-03-11T12:00:00Z", 2f / 6f)]  // quarta → 2
    [InlineData("2026-03-12T12:00:00Z", 3f / 6f)]  // quinta → 3
    [InlineData("2026-03-13T12:00:00Z", 4f / 6f)]  // sexta → 4
    [InlineData("2026-03-14T12:00:00Z", 5f / 6f)]  // sábado → 5
    [InlineData("2026-03-15T12:00:00Z", 6f / 6f)]  // domingo → 6
    public void Vectorize_DayOfWeek_CorrectMapping(string requestedAt, float expectedDim4)
    {
        // ARMADILHA: .NET DayOfWeek.Sunday=0, spec exige dom=6. Fórmula: (DayOfWeek+6)%7
        var req = LegitRequest with {
            Transaction = LegitRequest.Transaction with { RequestedAt = requestedAt }
        };
        Span<float> v = stackalloc float[16];
        Vectorizer.Vectorize(req, Norm, Mcc, v);
        Assert.Equal(expectedDim4, v[4], Delta);
    }

    // ── last_transaction não-nulo ──────────────────────────────────────

    [Fact]
    public void Vectorize_WithLastTransaction_CorrectMinutesAndKm()
    {
        var req = LegitRequest with {
            LastTransaction = new(
                Timestamp: "2026-03-11T17:45:53Z",  // 60 min antes
                KmFromCurrent: 50f)
        };
        Span<float> v = stackalloc float[16];
        Vectorizer.Vectorize(req, Norm, Mcc, v);

        Assert.Equal(60f / 1440f, v[5], Delta);  // 60 min / 1440 = 0.0417
        Assert.Equal(50f / 1000f, v[6], Delta);  // 50 km / 1000 = 0.05
    }

    // ── Clamp ─────────────────────────────────────────────────────────

    [Fact]
    public void Vectorize_AmountAboveMax_ClampedTo1()
    {
        var req = LegitRequest with {
            Transaction = LegitRequest.Transaction with { Amount = 15000f }
        };
        Span<float> v = stackalloc float[16];
        Vectorizer.Vectorize(req, Norm, Mcc, v);
        Assert.Equal(1.0f, v[0]);
    }
}
