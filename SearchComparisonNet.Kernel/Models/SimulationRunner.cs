namespace SearchComparisonNet.Kernel.Models;

public static class SimulationRunner
{
    public static SimulationRunResult Run(
        ISearch search,
        IReadOnlyList<int> queries,
        IProgress<double>? progress = null,
        int progressIntervalMs = ProgressReportPolicy.DefaultIntervalMs,
        CancellationToken token = default) =>
        Run(search, queries, TimeProvider.System, progress, progressIntervalMs, token);

    internal static SimulationRunResult Run(
        ISearch search,
        IReadOnlyList<int> queries,
        TimeProvider timeProvider,
        IProgress<double>? progress = null,
        int progressIntervalMs = ProgressReportPolicy.DefaultIntervalMs,
        CancellationToken token = default)
    {
        ArgumentNullException.ThrowIfNull(search);
        ArgumentNullException.ThrowIfNull(queries);
        ArgumentNullException.ThrowIfNull(timeProvider);
        ArgumentOutOfRangeException.ThrowIfZero(queries.Count);

        var totalNoOfIterations = 0.0;
        var start = timeProvider.GetTimestamp();
        var lastReportMs = -1L;
        for (var j = 0; j < queries.Count; j++)
        {
            token.ThrowIfCancellationRequested();
            var searchItem = search.FindItem(queries[j]);
            totalNoOfIterations += searchItem.NoOfIterations;
            var elapsedMs = (long)timeProvider.GetElapsedTime(start).TotalMilliseconds;
            if (ProgressReportPolicy.ShouldReport(j, queries.Count, elapsedMs, lastReportMs, progressIntervalMs))
            {
                lastReportMs = elapsedMs;
                progress?.Report((j + 1) * 100.0 / queries.Count);
            }
        }

        return new SimulationRunResult(totalNoOfIterations, timeProvider.GetElapsedTime(start));
    }
}

public readonly record struct SimulationRunResult(double TotalNoOfIterations, TimeSpan ElapsedTime)
{
    public double AverageMilliseconds(int count)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(count);
        return ElapsedTime.TotalMilliseconds / count;
    }
}
