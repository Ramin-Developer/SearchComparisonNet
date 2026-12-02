namespace SearchComparisonNet.Benchmarks;

[SimpleJob(warmupCount: 2, iterationCount: 3)]
[MemoryDiagnoser]
public class ComparisonWorkloadBenchmarks
{
    private const int QueryCount = 5_000;
    private const int Seed = 12345;
    private BinarySearch _search = null!;

    [GlobalSetup]
    public void Setup()
    {
        var generator = new DataGenerator(new DataParameters(10_000));
        _search = new BinarySearch(generator);
    }

    [Benchmark(Baseline = true)]
    public double PreviousTwoRandomStreams()
    {
        var random = new Random(Seed);
        return PreviousRun(random) + PreviousRun(random);
    }

    [Benchmark]
    public double SharedWorkload()
    {
        var random = new Random(Seed);
        var queries = new int[QueryCount];
        for (var i = 0; i < queries.Length; i++)
        {
            CancellationToken.None.ThrowIfCancellationRequested();
            queries[i] = random.Next(0, 49_999);
        }

        return SimulationRunner.Run(_search, queries).TotalNoOfIterations
            + SimulationRunner.Run(_search, queries).TotalNoOfIterations;
    }

    private double PreviousRun(Random random)
    {
        double iterations = 0;
        var watch = System.Diagnostics.Stopwatch.StartNew();
        long lastReportMs = -1;
        for (var i = 0; i < QueryCount; i++)
        {
            CancellationToken.None.ThrowIfCancellationRequested();
            iterations += _search.FindItem(random.Next(0, 49_999)).NoOfIterations;
            var elapsed = watch.ElapsedMilliseconds;
            if (ProgressReportPolicy.ShouldReport(i, QueryCount, elapsed, lastReportMs))
                lastReportMs = elapsed;
        }

        return iterations;
    }
}
