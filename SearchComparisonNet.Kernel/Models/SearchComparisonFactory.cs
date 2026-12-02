namespace SearchComparisonNet.Kernel.Models;

public sealed class SearchComparisonFactory : ISearchComparisonFactory
{
    public ISearchComparison Create(int noOfEntries, CancellationToken token = default)
    {
        // A single DataGenerator is shared by both strategies so they operate on an
        // identical dataset, which is a prerequisite for a meaningful comparison.
        var dataParams = new DataParameters(noOfEntries);
        var dataGen = new DataGenerator(dataParams, token);
        token.ThrowIfCancellationRequested();

        return new SearchComparison(new LinearSearch(dataGen), new BinarySearch(dataGen), dataGen.NextRandomNo);
    }

    private sealed class SearchComparison(ISearch linearSearch, ISearch binarySearch, Func<int> nextRandomNo) : ISearchComparison
    {
        public ISearch LinearSearch { get; } = linearSearch;

        public ISearch BinarySearch { get; } = binarySearch;

        public Func<int> NextRandomNo { get; } = nextRandomNo;
    }
}
