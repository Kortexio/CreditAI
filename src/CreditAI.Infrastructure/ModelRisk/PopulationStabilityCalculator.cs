namespace CreditAI.Infrastructure.ModelRisk;

public static class PopulationStabilityCalculator
{
    public static double CalculatePsi(IReadOnlyList<double> expectedPercentages, IReadOnlyList<double> actualPercentages)
    {
        if (expectedPercentages.Count != actualPercentages.Count || expectedPercentages.Count == 0)
            return 0;

        var psi = 0.0;
        for (var i = 0; i < expectedPercentages.Count; i++)
        {
            var expected = Math.Max(expectedPercentages[i], 0.0001);
            var actual = Math.Max(actualPercentages[i], 0.0001);
            psi += (actual - expected) * Math.Log(actual / expected);
        }

        return Math.Round(psi, 4);
    }

    public static int ResolveBucket(double value, int bucketCount)
    {
        var clamped = Math.Clamp(value, 0, 1);
        var index = (int)Math.Floor(clamped * bucketCount);
        return Math.Clamp(index, 0, bucketCount - 1);
    }

    public static int ResolveScoreBucket(int scorePoints, int bucketCount)
    {
        var normalized = Math.Clamp(scorePoints / 1000.0, 0, 0.999);
        var index = (int)Math.Floor(normalized * bucketCount);
        return Math.Clamp(index, 0, bucketCount - 1);
    }

    public static IReadOnlyList<double> ToPercentages(int[] bucketCounts)
    {
        var total = bucketCounts.Sum();
        if (total == 0)
            return bucketCounts.Select(_ => 1.0 / bucketCounts.Length).ToList();

        return bucketCounts.Select(c => (double)c / total).ToList();
    }
}
