using System.Numerics;

namespace Api;

internal static class KnnSearch
{
    // Sem estado estático mutável — cada request usa stackalloc, sem lock, sem contenção.
    public static void Knn5(ReadOnlySpan<float> query, RefDB db, Span<int> out5)
    {
        Span<(float dist, int idx)> top = stackalloc (float, int)[5];
        ScanChunk(query, db.Vectors, 0, db.Count, top);
        for (int i = 0; i < 5; i++) out5[i] = top[i].idx;
    }

    private static void ScanChunk(ReadOnlySpan<float> q, float[] vecs, int start, int end, Span<(float dist, int idx)> top)
    {
        // Inicializa com sentinelas para que InsertTop5 funcione uniformemente
        for (int i = 0; i < 5; i++) top[i] = (float.MaxValue, -1);

        int vw = Vector<float>.Count;   // 4 (SSE/AVX) ou 8 (AVX2)
        int passes = 16 / vw;             // 4 passes ou 2 passes

        for (int i = start; i < end; i++)
        {
            int offset = i * 16;

            // Pass 0 com early termination
            var d0 = new Vector<float>(q.Slice(0, vw)) - new Vector<float>(vecs, offset);
            float dist = Vector.Sum(d0 * d0);
            if (dist > top[4].dist) continue;

            // Passes restantes
            for (int p = 1; p < passes; p++)
            {
                int pOff = p * vw;
                var d = new Vector<float>(q.Slice(pOff, vw)) - new Vector<float>(vecs, offset + pOff);
                dist += Vector.Sum(d * d);
            }

            if (dist > top[4].dist) continue;
            InsertTop5(top, (dist, i));
        }
    }

    // Insertion sort em span de 5 elementos (mantém ordenação ascendente por dist).
    private static void InsertTop5(Span<(float dist, int idx)> top, (float dist, int idx) candidate)
    {
        int pos = 3;
        while (pos >= 0 && top[pos].dist > candidate.dist)
        {
            top[pos + 1] = top[pos];
            pos--;
        }
        top[pos + 1] = candidate;
    }
}
