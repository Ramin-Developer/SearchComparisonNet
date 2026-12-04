namespace SearchComparisonNet.Benchmarks;

// Both cases use arrays, but differ in their call paths and JIT optimizations; their timing
// difference does not isolate an ObservableCollection indexer or allocation cost.
[SimpleJob(warmupCount: 3, iterationCount: 5)]
[CPUUsageDiagnoser]
public class LinearSearchBenchmarks
{
    private LinearSearch _linear = null!;
    private int[] _data = null!;
    private int[] _queries = null!;

    [Params(10_000, 100_000, 500_000)]
    public int NoOfEntries { get; set; }

    private const int NoOfSearches = 1_000;

    [GlobalSetup]
    public void Setup()
    {
        var (generator, sortedArray, queries) = SearchWorkload.Build(NoOfEntries, NoOfSearches);
        _linear = new LinearSearch(generator);
        _data = sortedArray;
        _queries = queries;
    }

    [Benchmark(Baseline = true)]
    public long ProductionSearch()
    {
        long iterations = 0;
        foreach (var value in _queries)
        {
            iterations += _linear.FindItem(value).NoOfIterations;
        }

        return iterations;
    }

    [Benchmark]
    public long DirectArrayLoop()
    {
        long iterations = 0;
        var data = _data;
        foreach (var value in _queries)
        {
            int? targetIndex = null;
            var noOfIterations = 0;
            for (var i = 0; i < data.Length; i++)
            {
                noOfIterations++;
                if (data[i] < value)
                {
                    continue;
                }

                if (data[i] > value)
                {
                    break;
                }

                targetIndex = i;
                break;
            }

            var item = new SearchItem
            {
                TargetIndex = targetIndex,
                TargetValue = value,
                NoOfIterations = noOfIterations
            };
            iterations += item.NoOfIterations;
        }

        return iterations;
    }
}
