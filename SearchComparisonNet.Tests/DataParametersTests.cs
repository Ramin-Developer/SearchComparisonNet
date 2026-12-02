namespace SearchComparisonNet.Tests;

public class DataParametersTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(int.MinValue)]
    [InlineData(429_496_730)]
    [InlineData(int.MaxValue)]
    public void Constructor_rejects_unsupported_counts(int count)
    {
        var error = Assert.Throws<ArgumentOutOfRangeException>(() => new DataParameters(count));

        Assert.Equal("noOfEntries", error.ParamName);
        Assert.Equal(count, error.ActualValue);
    }

    [Theory]
    [InlineData(1, 4)]
    [InlineData(10_000, 49_999)]
    [InlineData(429_496_729, 2_147_483_644)]
    public void Accepted_counts_produce_expected_exclusive_upper_bound(int count, int maxValue)
    {
        var parameters = new DataParameters(count);

        Assert.Equal(count, parameters.NoOfEntries);
        Assert.Equal(0, parameters.MinEntryValue);
        Assert.Equal(maxValue, parameters.MaxEntryValue);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(429_496_730)]
    public void Invalid_assignment_preserves_previous_count_and_bounds(int count)
    {
        var parameters = new DataParameters(2);

        var error = Assert.Throws<ArgumentOutOfRangeException>(() => parameters.NoOfEntries = count);

        Assert.Equal("noOfEntries", error.ParamName);
        Assert.Equal(count, error.ActualValue);
        Assert.Equal(2, parameters.NoOfEntries);
        Assert.Equal(9, parameters.MaxEntryValue);
    }

    [Fact]
    public void Valid_assignment_updates_bounds()
    {
        var parameters = new DataParameters(1) { NoOfEntries = 3 };

        Assert.Equal(3, parameters.NoOfEntries);
        Assert.Equal(14, parameters.MaxEntryValue);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(429_496_730)]
    public void Factory_rejects_unsupported_counts(int count)
    {
        var error = Assert.Throws<ArgumentOutOfRangeException>(() =>
            new SearchComparisonFactory().Create(count, TestContext.Current.CancellationToken));

        Assert.Equal("noOfEntries", error.ParamName);
        Assert.Equal(count, error.ActualValue);
    }

    [Fact]
    public void Generator_rejects_null_parameters()
    {
        var error = Assert.Throws<ArgumentNullException>(() => new DataGenerator(null!));

        Assert.Equal("dataParams", error.ParamName);
    }

    [Fact]
    public void Generator_retains_its_configuration_when_parameters_change()
    {
        var parameters = new DataParameters(2);
        var generator = new DataGenerator(parameters);

        parameters.NoOfEntries = 3;

        Assert.Equal(2, generator.NoOfEntries);
        Assert.Equal(9, generator.MaxValue);
        Assert.Equal(2, generator.Data.Length);
        Assert.All(generator.Data, value => Assert.InRange(value, 0, 8));
    }
}
