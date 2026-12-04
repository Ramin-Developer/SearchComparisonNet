using SearchComparisonNet.Kernel.Interfaces;

namespace SearchComparisonNet.Benchmarks;

[SimpleJob(warmupCount: 2, iterationCount: 5)]
[MemoryDiagnoser]
public class SimulationRunnerOverheadBenchmarks
{
    private const int NoOfSearches = 1_000;
    private const int ProgressCheckInterval = 64;

    private ISearch _search = null!;
    private int[] _queries = null!;

    [Params(10_000, 500_000)]
    public int NoOfEntries { get; set; }

    [Params("Linear", "Binary")]
    public string Algorithm { get; set; } = null!;

    [GlobalSetup]
    public void Setup()
    {
        var (generator, _, queries) = SearchWorkload.Build(NoOfEntries, NoOfSearches);
        _search = Algorithm switch
        {
            "Linear" => new LinearSearch(generator),
            "Binary" => new BinarySearch(generator),
            _ => throw new InvalidOperationException($"Unsupported search algorithm: {Algorithm}")
        };
        _queries = queries;

        var runnerIterations = SimulationRunner.Run(_search, _queries).TotalNoOfIterations;
        var loopIterations = RunWithoutRunnerOverhead();
        var batchedIterations = RunWithBatchedProgressChecks();
        if (runnerIterations != loopIterations || runnerIterations != batchedIterations)
            throw new InvalidOperationException("The benchmark variants must produce identical iteration totals.");
    }

    [Benchmark(Baseline = true)]
    public double WithSimulationRunner() =>
        SimulationRunner.Run(_search, _queries).TotalNoOfIterations;

    [Benchmark]
    public double WithBatchedProgressChecks() => RunWithBatchedProgressChecks();

    [Benchmark]
    public double SearchLoopWithoutTimingOrProgressPolicy() => RunWithoutRunnerOverhead();

    private double RunWithBatchedProgressChecks()
    {
        var timeProvider = TimeProvider.System;
        var start = timeProvider.GetTimestamp();
        var lastReportMs = -1L;
        double totalIterations = 0;
        for (var index = 0; index < _queries.Length; index++)
        {
            CancellationToken.None.ThrowIfCancellationRequested();
            totalIterations += _search.FindItem(_queries[index]).NoOfIterations;
            if (index % ProgressCheckInterval != 0 && index != _queries.Length - 1)
                continue;

            var elapsedMs = (long)timeProvider.GetElapsedTime(start).TotalMilliseconds;
            if (ProgressReportPolicy.ShouldReport(index, _queries.Length, elapsedMs, lastReportMs))
                lastReportMs = elapsedMs;
        }

        _ = timeProvider.GetElapsedTime(start);
        return totalIterations;
    }

    private double RunWithoutRunnerOverhead()
    {
        double totalIterations = 0;
        foreach (var query in _queries)
        {
            CancellationToken.None.ThrowIfCancellationRequested();
            totalIterations += _search.FindItem(query).NoOfIterations;
        }

        return totalIterations;
    }
}
