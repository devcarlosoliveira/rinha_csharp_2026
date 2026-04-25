using System.Collections.Frozen;
using System.Text.Json;

namespace Api;

internal static class Handlers
{
    public static async Task FraudScore(
        HttpContext ctx,
        RefDB db,
        NormalizationConstants norm,
        FrozenDictionary<string, float> mcc)
    {
        try
        {
            var req = await ctx.Request.ReadFromJsonAsync(AppJsonContext.Default.FraudScoreRequest);

            Span<float> qArr = stackalloc float[16];
            Vectorizer.Vectorize(req!, norm, mcc, qArr);

            Span<int> top5 = stackalloc int[5];
            KnnSearch.Knn5(qArr, db, top5);

            int frauds = 0;
            for (int i = 0; i < 5; i++)
                if (db.IsFraud[top5[i]]) frauds++;

            float score = frauds / 5f;
            var response = new FraudScoreResponse(score < 0.6f, score);

            ctx.Response.StatusCode  = 200;
            ctx.Response.ContentType = "application/json";
            await ctx.Response.WriteAsJsonAsync(response, AppJsonContext.Default.FraudScoreResponse);
        }
        catch
        {
            // Nunca retornar 5xx: Err pesa 5x no score de detecção
            ctx.Response.StatusCode  = 200;
            ctx.Response.ContentType = "application/json";
            await ctx.Response.WriteAsJsonAsync(
                new FraudScoreResponse(true, 0.0f),
                AppJsonContext.Default.FraudScoreResponse);
        }
    }
}
