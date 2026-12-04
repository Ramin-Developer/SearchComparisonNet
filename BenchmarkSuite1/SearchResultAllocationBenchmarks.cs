using SearchComparisonNet.Kernel.Interfaces;
using System.Runtime.InteropServices;
using System.Security.Cryptography;

namespace SearchComparisonNet.Benchmarks;

[SimpleJob(warmupCount: 3, iterationCount: 8)]
[MemoryDiagnoser]
public class SearchResultAllocationBenchmarks
{
    private const int NoOfSearches = 5_000;
    private ISearch _production = null!;
    private IValueSearch _candidate = null!;
    private int[] _queries = null!;
    private readonly ProgressSink _progress = new();

    [Params(10_000, 500_000)]
    public int NoOfEntries { get; set; }

    [Params("Linear", "Binary")]
    public string Algorithm { get; set; } = null!;

    [GlobalSetup]
    public void Setup()
    {
        var (generator, data, queries) = SearchWorkload.Build(NoOfEntries, NoOfSearches);
        (ISearch Production, IValueSearch Candidate) searches = Algorithm switch
        {
            "Linear" => (new LinearSearch(generator), new ValueLinearSearch(data)),
            "Binary" => (new BinarySearch(generator), new ValueBinarySearch(data)),
            _ => throw new InvalidOperationException($"Unsupported search algorithm: {Algorithm}")
        };
        _production = searches.Production;
        _candidate = searches.Candidate;
        _queries = queries;

        foreach (int query in queries.Concat([int.MinValue, data[0], data[^1], int.MaxValue]))
        {
            var expected = _production.FindItem(query);
            var actual = _candidate.FindItem(query);
            if (expected.TargetIndex != actual.TargetIndex || expected.TargetValue != actual.TargetValue ||
                expected.NoOfIterations != actual.NoOfIterations)
                throw new InvalidOperationException($"Search result mismatch for {Algorithm}, query {query}.");
        }

        var productionProgress = new ProgressSink();
        var candidateProgress = new ProgressSink();
        var production = SimulationRunner.Run(_production, queries, productionProgress);
        var candidate = RunCandidate(candidateProgress);
        if (production.TotalNoOfIterations != candidate.TotalNoOfIterations ||
            productionProgress.LastValue != 100 || candidateProgress.LastValue != 100)
            throw new InvalidOperationException("Simulation totals and final progress must match.");

        Console.WriteLine($"Validated {Algorithm}: entries={NoOfEntries}, queries={NoOfSearches}, " +
            $"iterations={production.TotalNoOfIterations}, dataset={Fingerprint(data)}, queries={Fingerprint(queries)}");
    }

    [Benchmark(Baseline = true)]
    public double Production() => SimulationRunner.Run(_production, _queries, _progress).TotalNoOfIterations;

    [Benchmark]
    public double ValueResultCandidate() => RunCandidate(_progress).TotalNoOfIterations;

    private SimulationRunResult RunCandidate(IProgress<double> progress)
    {
        var timeProvider = TimeProvider.System;
        var totalNoOfIterations = 0.0;
        var start = timeProvider.GetTimestamp();
        var lastReportMs = -1L;
        for (var j = 0; j < _queries.Length; j++)
        {
            CancellationToken.None.ThrowIfCancellationRequested();
            var searchItem = _candidate.FindItem(_queries[j]);
            totalNoOfIterations += searchItem.NoOfIterations;
            var elapsedMs = (long)timeProvider.GetElapsedTime(start).TotalMilliseconds;
            if (ProgressReportPolicy.ShouldReport(j, _queries.Length, elapsedMs, lastReportMs))
            {
                lastReportMs = elapsedMs;
                progress.Report((j + 1) * 100.0 / _queries.Length);
            }
        }

        return new SimulationRunResult(totalNoOfIterations, timeProvider.GetElapsedTime(start));
    }

    private static string Fingerprint(int[] values) =>
        Convert.ToHexString(SHA256.HashData(MemoryMarshal.AsBytes(values.AsSpan())));

    private readonly record struct ValueSearchResult(int? TargetIndex, int TargetValue, int NoOfIterations);

    private interface IValueSearch
    {
        ValueSearchResult FindItem(int value);
    }

    private sealed class ValueLinearSearch(int[] data) : IValueSearch
    {
        public ValueSearchResult FindItem(int value)
        {
            int? targetIndex = null;
            var noOfIterations = 0;
            for (var i = 0; i < data.Length; i++)
            {
                noOfIterations++;
                if (data[i] < value)
                    continue;
                if (data[i] > value)
                    break;
                targetIndex = i;
                break;
            }

            return new ValueSearchResult(targetIndex, value, noOfIterations);
        }
    }

    private sealed class ValueBinarySearch(int[] data) : IValueSearch
    {
        public ValueSearchResult FindItem(int value)
        {
            var low = 0;
            var high = data.Length - 1;
            var noOfIterations = 0;
            while (true)
            {
                noOfIterations++;
                if (low > high)
                    return new ValueSearchResult(null, value, noOfIterations);
                var mid = low + (high - low) / 2;
                if (data[mid] == value)
                    return new ValueSearchResult(mid, value, noOfIterations);
                if (data[mid] > value)
                    high = mid - 1;
                else
                    low = mid + 1;
            }
        }
    }

    private sealed class ProgressSink : IProgress<double>
    {
        public double LastValue { get; private set; }

        public void Report(double value) => LastValue = value;
    }
}
