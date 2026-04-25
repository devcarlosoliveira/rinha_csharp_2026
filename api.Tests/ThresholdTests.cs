using System.Text.Json;
using Api;
using Xunit;

namespace Api.Tests;

public class ThresholdTests
{
    // Os 6 valores possíveis de fraud_score: 0/5, 1/5, 2/5, 3/5, 4/5, 5/5
    [Theory]
    [InlineData(0, true)]   // 0.0 < 0.6 → approved
    [InlineData(1, true)]   // 0.2 < 0.6 → approved
    [InlineData(2, true)]   // 0.4 < 0.6 → approved
    [InlineData(3, false)]  // 0.6 >= 0.6 → denied
    [InlineData(4, false)]  // 0.8 >= 0.6 → denied
    [InlineData(5, false)]  // 1.0 >= 0.6 → denied
    public void Threshold_06_ApprovesOrDenies(int fraudsOutOf5, bool expectedApproved)
    {
        float score = fraudsOutOf5 / 5f;
        bool approved = score < 0.6f;
        Assert.Equal(expectedApproved, approved);
    }

    // ARMADILHA: STJ serializa float 0f como "0" e 1f como "1" sem o decimal.
    // FraudScoreConverter deve garantir "0.0" e "1.0".
    [Theory]
    [InlineData(0, "0.0")]
    [InlineData(1, "0.2")]
    [InlineData(2, "0.4")]
    [InlineData(3, "0.6")]
    [InlineData(4, "0.8")]
    [InlineData(5, "1.0")]
    public void FraudScore_Serialization_HasDecimal(int fraudsOutOf5, string expectedValue)
    {
        float score = fraudsOutOf5 / 5f;
        var response = new FraudScoreResponse(score < 0.6f, score);
        string json = JsonSerializer.Serialize(response, AppJsonContext.Default.FraudScoreResponse);

        // json deve conter "fraud_score":0.0 (sem espaço, com decimal)
        Assert.Contains($"\"fraud_score\":{expectedValue}", json);
    }
}
