namespace SearchComparisonNet.Benchmarks;

// Seed both inputs so independently launched benchmark cases use the same workload.
internal static class SearchWorkload
{
    public const int DatasetSeed = 54321;
    public const int QuerySeed = 12345;

    public static (DataGenerator Generator, int[] SortedArray, int[] Queries) Build(int noOfEntries, int noOfSearches)
    {
        var dataParams = new DataParameters(noOfEntries);
        var generator = new DataGenerator(dataParams, new Random(DatasetSeed), CancellationToken.None);
        var sortedArray = generator.Data.ToArray();

        var rng = new Random(QuerySeed);
        var queries = new int[noOfSearches];
        for (var i = 0; i < noOfSearches; i++)
        {
            queries[i] = rng.Next(dataParams.MinEntryValue, dataParams.MaxEntryValue);
        }

        return (generator, sortedArray, queries);
    }
}
