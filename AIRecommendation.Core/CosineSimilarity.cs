namespace AIRecommendation.Core;

/// [REFERENCE]: CosineSimilarity
/// [PURPOSE]: Provides cosine similarity for float vectors.
public static class CosineSimilarity
{
    /// [REFERENCE]: Compute
    /// [PURPOSE]: Computes cosine similarity between two equal-length vectors.
    public static double Compute(float[] a, float[] b)
    {
        if (a is null || b is null || a.Length == 0 || b.Length == 0 || a.Length != b.Length)
            return 0d;

        double dot = 0d;
        double normA = 0d;
        double normB = 0d;

        for (var i = 0; i < a.Length; i++)
        {
            dot += a[i] * b[i];
            normA += a[i] * a[i];
            normB += b[i] * b[i];
        }

        if (normA <= 0d || normB <= 0d)
            return 0d;

        return dot / (Math.Sqrt(normA) * Math.Sqrt(normB));
    }
}