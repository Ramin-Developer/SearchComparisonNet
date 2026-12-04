namespace SearchComparisonNet.Kernel.Interfaces;

public interface IDataGenerator
{
    int NoOfEntries { get; }

    int MinValue { get; }

    int MaxValue { get; }

    int NextRandomNo();

    IReadOnlyList<int> Data { get; }
}
