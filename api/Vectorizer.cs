using System.Collections.Frozen;
using System.Globalization;

namespace Api;

internal static class Vectorizer
{
    public static void Vectorize(
        FraudScoreRequest req,
        NormalizationConstants norm,
        FrozenDictionary<string, float> mcc,
        Span<float> v)  // length 16
    {
        var ts = ParseUtc(req.Transaction.RequestedAt);

        v[0]  = Clamp01(req.Transaction.Amount / norm.MaxAmount);
        v[1]  = Clamp01(req.Transaction.Installments / norm.MaxInstallments);
        v[2]  = Clamp01((req.Transaction.Amount / req.Customer.AvgAmount) / norm.AmountVsAvgRatio);
        v[3]  = ts.Hour / 23f;
        v[4]  = SpecDayOfWeek(ts) / 6f;

        if (req.LastTransaction is null)
        {
            v[5] = -1f;
            v[6] = -1f;
        }
        else
        {
            var prev = ParseUtc(req.LastTransaction.Timestamp);
            float mins = (float)(ts - prev).TotalMinutes;
            v[5] = Clamp01(mins / norm.MaxMinutes);
            v[6] = Clamp01(req.LastTransaction.KmFromCurrent / norm.MaxKm);
        }

        v[7]  = Clamp01(req.Terminal.KmFromHome / norm.MaxKm);
        v[8]  = Clamp01(req.Customer.TxCount24h / norm.MaxTxCount24h);
        v[9]  = req.Terminal.IsOnline    ? 1f : 0f;
        v[10] = req.Terminal.CardPresent ? 1f : 0f;
        v[11] = req.Customer.KnownMerchants.AsSpan().Contains(req.Merchant.Id) ? 0f : 1f;
        v[12] = mcc.GetValueOrDefault(req.Merchant.Mcc, 0.5f);
        v[13] = Clamp01(req.Merchant.AvgAmount / norm.MaxMerchantAvgAmount);
        v[14] = 0f;
        v[15] = 0f;
    }

    private static float Clamp01(float x) => MathF.Max(0f, MathF.Min(1f, x));

    // ARMADILHA: .NET DayOfWeek.Sunday=0, spec exige domingo=6.
    private static int SpecDayOfWeek(DateTime utc) => ((int)utc.DayOfWeek + 6) % 7;

    // ARMADILHA: InvariantGlobalization=true requer flags explícitas de UTC.
    private static DateTime ParseUtc(string s) =>
        DateTime.Parse(s, CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal);
}
