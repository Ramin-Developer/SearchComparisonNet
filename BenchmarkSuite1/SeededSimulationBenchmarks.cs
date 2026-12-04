using SearchComparisonNet.Kernel.Interfaces;
using System.Runtime.InteropServices;
using System.Security.Cryptography;

namespace SearchComparisonNet.Benchmarks;

[SimpleJob(warmupCount: 2, iterationCount: 5)]
[MemoryDiagnoser]
public class SeededSimulationBenchmarks
{
    private ISearch _linear = null!;
    private ISearch _binary = null!;
    private int[] _queries = null!;
    private readonly ProgressSink _progress = new();

    [Params(10_000, 500_000)]
    public int NoOfEntries { get; set; }

    [Params(1_000, 5_000)]
    public int NoOfSearches { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        var (generator, data, queries) = SearchWorkload.Build(NoOfEntries, NoOfSearches);
        _linear = new LinearSearch(generator);
        _binary = new BinarySearch(generator);
        _queries = queries;

        foreach (var search in new[] { _linear, _binary })
        {
            var productionProgress = new ProgressSink();
            var batchedProgress = new ProgressSink();
            var production = SimulationRunner.Run(search, queries, productionProgress);
            var batched = SimulationFullSessionBenchmarks.RunBatched(search, queries, batchedProgress);
            if (production.TotalNoOfIterations != batched.TotalNoOfIterations ||
                productionProgress.LastValue != 100 || batchedProgress.LastValue != 100)
                throw new InvalidOperationException("Variants must produce identical iteration totals and final progress.");

            Console.WriteLine($"Validated {search.GetType().Name}: iterations={production.TotalNoOfIterations}, final progress=100%");
        }

        Console.WriteLine($"Workload fingerprints: entries={NoOfEntries}, queries={NoOfSearches}, " +
            $"dataset={Fingerprint(data)}, queries={Fingerprint(queries)}");
    }

    [Benchmark(Baseline = true)]
    public double Production() => Run(batched: false);

    [Benchmark]
    public double Batched() => Run(batched: true);

    private double Run(bool batched)
    {
        var linear = batched
            ? SimulationFullSessionBenchmarks.RunBatched(_linear, _queries, _progress)
            : SimulationRunner.Run(_linear, _queries, _progress);
        var binary = batched
            ? SimulationFullSessionBenchmarks.RunBatched(_binary, _queries, _progress)
            : SimulationRunner.Run(_binary, _queries, _progress);
        return linear.TotalNoOfIterations + binary.TotalNoOfIterations;
    }

    private static string Fingerprint(int[] values) =>
        Convert.ToHexString(SHA256.HashData(MemoryMarshal.AsBytes(values.AsSpan())));

    private sealed class ProgressSink : IProgress<double>
    {
        public double LastValue { get; private set; }

        public void Report(double value) => LastValue = value;
    }
}
