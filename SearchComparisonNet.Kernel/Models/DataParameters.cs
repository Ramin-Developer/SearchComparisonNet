namespace SearchComparisonNet.Kernel.Models;

public class DataParameters(int noOfEntries)
{
    public const int MaxSupportedNoOfEntries = int.MaxValue / 5;

    private int _noOfEntries = ValidateNoOfEntries(noOfEntries);

    public int NoOfEntries
    {
        get => _noOfEntries;
        set => _noOfEntries = ValidateNoOfEntries(value);
    }

    public int MinEntryValue => ProblemConstants.MinEntryValue;

    public int MaxEntryValue => CalculateMaxEntryValue(NoOfEntries);

    internal static int CalculateMaxEntryValue(int noOfEntries) => (5 * noOfEntries) - 1;

    private static int ValidateNoOfEntries(int noOfEntries)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(noOfEntries, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(noOfEntries, MaxSupportedNoOfEntries);
        return noOfEntries;
    }
}
