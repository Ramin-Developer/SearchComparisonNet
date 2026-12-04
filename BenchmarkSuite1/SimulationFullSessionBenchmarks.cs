using SearchComparisonNet.Kernel.Interfaces;

namespace SearchComparisonNet.Benchmarks;

[SimpleJob(warmupCount: 2, iterationCount: 5)]
[MemoryDiagnoser]
public class SimulationFullSessionBenchmarks
{
    private const int ProgressCheckInterval = 64;
    private readonly SearchComparisonFactory _factory = new();

    [Params(10_000, 500_000)]
    public int NoOfEntries { get; set; }

    [Params(1_000, 5_000)]
    public int NoOfSearches { get; set; }

    [GlobalSetup]
    public void ValidateVariants()
    {
        var comparison = _factory.Create(NoOfEntries);
        var queries = CreateQueries(comparison);
        foreach (var search in new[] { comparison.LinearSearch, comparison.BinarySearch })
        {
            var productionProgress = new ProgressSink();
            var batchedProgress = new ProgressSink();
            var production = SimulationRunner.Run(search, queries, productionProgress);
            var batched = RunBatched(search, queries, batchedProgress);
            if (production.TotalNoOfIterations != batched.TotalNoOfIterations ||
                productionProgress.LastValue != 100 || batchedProgress.LastValue != 100)
                throw new InvalidOperationException("Session variants must produce equal iteration totals and final progress.");
        }
    }

    [Benchmark(Baseline = true)]
    public double ProductionSession() => RunSession(batched: false);

    [Benchmark]
    public double BatchedSession() => RunSession(batched: true);

    private double RunSession(bool batched)
    {
        var comparison = _factory.Create(NoOfEntries);
        var queries = CreateQueries(comparison);
        var progress = new ProgressSink();
        var linear = batched
            ? RunBatched(comparison.LinearSearch, queries, progress)
            : SimulationRunner.Run(comparison.LinearSearch, queries, progress);
        var binary = batched
            ? RunBatched(comparison.BinarySearch, queries, progress)
            : SimulationRunner.Run(comparison.BinarySearch, queries, progress);
        return linear.TotalNoOfIterations + binary.TotalNoOfIterations + progress.ReportCount;
    }

    private int[] CreateQueries(ISearchComparison comparison)
    {
        var queries = new int[NoOfSearches];
        for (var i = 0; i < queries.Length; i++)
        {
            CancellationToken.None.ThrowIfCancellationRequested();
            queries[i] = comparison.NextRandomNo();
        }

        return queries;
    }

    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "CA1859", Justification = "Match the production runner's query interface for comparison.")]
    internal static SimulationRunResult RunBatched(ISearch search, IReadOnlyList<int> queries, IProgress<double> progress)
    {
        var clock = TimeProvider.System;
        var start = clock.GetTimestamp();
        var lastReportMs = -1L;
        double totalIterations = 0;
        for (var i = 0; i < queries.Count; i++)
        {
            CancellationToken.None.ThrowIfCancellationRequested();
            totalIterations += search.FindItem(queries[i]).NoOfIterations;
            if (i % ProgressCheckInterval != 0 && i != queries.Count - 1)
                continue;

            var elapsedMs = (long)clock.GetElapsedTime(start).TotalMilliseconds;
            if (ProgressReportPolicy.ShouldReport(i, queries.Count, elapsedMs, lastReportMs))
            {
                lastReportMs = elapsedMs;
                progress.Report((i + 1) * 100.0 / queries.Count);
            }
        }

        return new SimulationRunResult(totalIterations, clock.GetElapsedTime(start));
    }

    private sealed class ProgressSink : IProgress<double>
    {
        public int ReportCount { get; private set; }
        public double LastValue { get; private set; }

        public void Report(double value)
        {
            ReportCount++;
            LastValue = value;
        }
    }
}
