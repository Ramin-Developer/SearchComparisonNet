namespace SearchComparisonNet.ViewModelTests;

public class ViewModelBaseTests
{
    [Fact]
    public void New_instance_reports_no_errors()
    {
        var sut = new ViewModelBase();

        Assert.Multiple(
            () => Assert.False(sut.HasErrors),
            () => Assert.Empty(sut.GetErrors(null)));
    }

    [Theory]
    [ClassData(typeof(PropertyNameData))]
    public void GetErrors_is_empty_for_every_property(string? propertyName)
    {
        var sut = new ViewModelBase();

        Assert.Empty(sut.GetErrors(propertyName));
    }

    [Fact]
    public void Errors_are_reported_per_property_and_cleared_on_recovery()
    {
        var sut = ViewModelFactory.Create();
        var notifications = new List<string?>();
        sut.ErrorsChanged += (_, e) => notifications.Add(e.PropertyName);

        sut.NoOfEntriesText = "not-a-number";
        sut.NoOfSearchesText = "0";

        Assert.True(sut.HasErrors);
        Assert.Equal(new[] { ProblemConstants.InvalidNoOfEntriesMsg }, sut.GetErrors(nameof(MainViewModel.NoOfEntriesText)).Cast<string>());
        Assert.Equal(new[] { ProblemConstants.OutOfRangeNoOfSearchesMsg }, sut.GetErrors(nameof(MainViewModel.NoOfSearchesText)).Cast<string>());
        Assert.Equal(2, sut.GetErrors(null).Cast<string>().Count());

        sut.NoOfEntriesText = ProblemConstants.MinNoOfEntries.ToString();
        Assert.True(sut.HasErrors);
        Assert.Empty(sut.GetErrors(nameof(MainViewModel.NoOfEntriesText)));
        sut.NoOfSearchesText = ProblemConstants.MinNoOfSearches.ToString();

        Assert.False(sut.HasErrors);
        Assert.Empty(sut.GetErrors(null));
        Assert.Equal(new[] { nameof(MainViewModel.NoOfEntriesText), nameof(MainViewModel.NoOfSearchesText),
            nameof(MainViewModel.NoOfEntriesText), nameof(MainViewModel.NoOfSearchesText) }, notifications);
    }
}

// A new instance has no errors for any property, including the aggregate query.
public sealed class PropertyNameData : TheoryData<string?>
{
    public PropertyNameData()
    {
        Add((string?)null);
        Add(string.Empty);
        Add(nameof(MainViewModel.NoOfEntriesText));
        Add(nameof(MainViewModel.NoOfSearchesText));
        Add("UnknownProperty");
    }
}
