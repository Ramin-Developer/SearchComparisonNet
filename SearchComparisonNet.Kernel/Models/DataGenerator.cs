namespace SearchComparisonNet.Kernel.Models;

public class DataGenerator : IDataGenerator, IDataArrayProvider
{
    private readonly int[] _data;

    public DataGenerator(DataParameters dataParams, CancellationToken token = default)
        : this(dataParams, new Random(), token)
    {
    }

    internal DataGenerator(DataParameters dataParams, Random random, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(dataParams);
        Random = random;
        NoOfEntries = dataParams.NoOfEntries;
        MinValue = dataParams.MinEntryValue;
        MaxValue = DataParameters.CalculateMaxEntryValue(NoOfEntries);
        _data = GenerateData(token);
        Data = Array.AsReadOnly(_data);
    }

    public IReadOnlyList<int> Data { get; }

    int[] IDataArrayProvider.DataArray => _data;

    public int NoOfEntries { get; }

    public int MinValue { get; }

    public int MaxValue { get; }

    public int NextRandomNo() => Random.Next(MinValue, MaxValue);

    private Random Random { get; }

    private int[] GenerateData(CancellationToken token)
    {
        // Track membership in a compact bitset over the sampling domain [MinValue, MaxValue)
        // instead of a HashSet<int>. This avoids the HashSet Entry[] LOH allocations and lets
        // us collect the values in ascending order directly, so no separate sort is needed.
        var domainSize = MaxValue - MinValue;
        var seen = new BitArray(domainSize);
        token.ThrowIfCancellationRequested();

        var result = new int[NoOfEntries];
        var count = 0;
        while (count < NoOfEntries)
        {
            token.ThrowIfCancellationRequested();
            var offset = Random.Next(MinValue, MaxValue) - MinValue;
            if (seen[offset])
            { continue; }

            seen[offset] = true;
            count++;
        }

        var index = 0;
        for (var offset = 0; offset < domainSize && index < NoOfEntries; offset++)
        {
            token.ThrowIfCancellationRequested();
            if (seen[offset])
            { result[index++] = offset + MinValue; }
        }

        token.ThrowIfCancellationRequested();
        return result;
    }
}
