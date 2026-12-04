namespace SearchComparisonNet.Kernel.Models;

internal interface IDataArrayProvider
{
    int[] DataArray { get; }
}

public abstract class SearchBase(IDataGenerator dataGen) : ISearch
{
    public int NoOfEntries => Data.Length;

    public int this[int index] => Data[index];

    public abstract ISearchItem FindItem(int value);

    protected int[] Data { get; } = dataGen is IDataArrayProvider provider
        ? provider.DataArray
        : [.. dataGen.Data];
}
