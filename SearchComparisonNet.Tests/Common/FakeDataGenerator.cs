namespace SearchComparisonNet.Tests.Common;

// Deterministic IDataGenerator test double over a caller-supplied, already-sorted dataset.
// Lets the search algorithms be exercised against precise, repeatable data (empty, single
// element, boundaries) without the randomness of the production DataGenerator.
internal sealed class FakeDataGenerator(params int[] data) : IDataGenerator
{
    private int _nextIndex;

    public int NoOfEntries { get; } = data.Length;

    public int MinValue { get; } = data.Length == 0 ? 0 : data[0];

    public int MaxValue { get; } = data.Length == 0 ? 0 : data[^1];

    public IReadOnlyList<int> Data { get; } = Array.AsReadOnly(data);

    // Returns the supplied values in order, cycling, so callers that need a probe value get a
    // deterministic, in-range result. Returns 0 for an empty dataset.
    public int NextRandomNo()
    {
        if (Data.Count == 0)
        { return 0; }

        var value = Data[_nextIndex % Data.Count];
        _nextIndex++;
        return value;
    }
}
