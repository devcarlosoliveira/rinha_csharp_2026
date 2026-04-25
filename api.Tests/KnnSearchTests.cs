using Api;
using Xunit;

namespace Api.Tests;

public class KnnSearchTests
{
    // Dataset: 10 vetores, apenas dim 0 varia, resto zero.
    // Query: todos zeros.
    // Distâncias quadráticas: vec[i] tem dim0 = (i+1)*0.1 → dist² = ((i+1)*0.1)²
    // Top-5: índices 0,1,2,3,4 (menores distâncias)
    // Labels: 0=legit, 1=fraud, 2=fraud, 3=fraud, 4=fraud, 5..9=legit
    // fraud_score = 4/5 = 0.8

    private static RefDB BuildSmallDb()
    {
        int n = 10;
        float[] vecs = new float[n * 16];
        bool[] isFraud = new bool[n];

        for (int i = 0; i < n; i++)
        {
            vecs[i * 16 + 0] = (i + 1) * 0.1f;  // dim 0 varia; resto = 0
            isFraud[i] = i >= 1 && i <= 4;        // índices 1,2,3,4 = fraud
        }

        return new RefDB(vecs, isFraud, n);
    }

    [Fact]
    public void Knn5_SmallDataset_ReturnsCorrectTop5Indices()
    {
        var db = BuildSmallDb();
        float[] query = new float[16];  // todos zeros

        Span<int> out5 = stackalloc int[5];
        KnnSearch.Knn5(query, db, out5);

        int[] top5 = out5.ToArray();
        Assert.Contains(0, top5);
        Assert.Contains(1, top5);
        Assert.Contains(2, top5);
        Assert.Contains(3, top5);
        Assert.Contains(4, top5);
    }

    [Fact]
    public void Knn5_SmallDataset_CorrectFraudScore()
    {
        var db = BuildSmallDb();
        float[] query = new float[16];

        Span<int> out5 = stackalloc int[5];
        KnnSearch.Knn5(query, db, out5);

        int fraudCount = 0;
        foreach (int idx in out5) if (db.IsFraud[idx]) fraudCount++;

        Assert.Equal(4, fraudCount);
        Assert.Equal(0.8f, fraudCount / 5f, precision: 3);
    }

    [Fact]
    public void Knn5_AllLegit_FraudScoreZero()
    {
        int n = 10;
        float[] vecs = new float[n * 16];
        bool[] isFraud = new bool[n];  // todos false
        for (int i = 0; i < n; i++) vecs[i * 16] = (i + 1) * 0.1f;
        var db = new RefDB(vecs, isFraud, n);

        float[] query = new float[16];
        Span<int> out5 = stackalloc int[5];
        KnnSearch.Knn5(query, db, out5);

        int fraudCount = 0;
        foreach (int idx in out5) if (db.IsFraud[idx]) fraudCount++;
        Assert.Equal(0, fraudCount);
        Assert.Equal(0.0f, fraudCount / 5f);
    }

    [Fact]
    public void Knn5_AllFraud_FraudScoreOne()
    {
        int n = 10;
        float[] vecs = new float[n * 16];
        bool[] isFraud = new bool[n];
        for (int i = 0; i < n; i++) { vecs[i * 16] = (i + 1) * 0.1f; isFraud[i] = true; }
        var db = new RefDB(vecs, isFraud, n);

        float[] query = new float[16];
        Span<int> out5 = stackalloc int[5];
        KnnSearch.Knn5(query, db, out5);

        int fraudCount = 0;
        foreach (int idx in out5) if (db.IsFraud[idx]) fraudCount++;
        Assert.Equal(5, fraudCount);
        Assert.Equal(1.0f, fraudCount / 5f);
    }
}
