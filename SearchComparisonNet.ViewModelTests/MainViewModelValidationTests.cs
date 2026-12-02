namespace SearchComparisonNet.ViewModelTests;

// Shared helpers for constructing a MainViewModel with deterministic fakes.
internal static class ViewModelFactory
{
    public static MainViewModel Create(out FakeSearchComparisonFactory factory, ISearchComparison? comparison = null)
    {
        factory = new FakeSearchComparisonFactory(comparison);
        return new MainViewModel(factory);
    }

    public static MainViewModel Create() => new(new FakeSearchComparisonFactory());
}

public class MainViewModelValidationTests
{
    [Fact]
    public void New_view_model_starts_valid_with_default_inputs()
    {
        var sut = ViewModelFactory.Create();

        // The constructor seeds the valid InitialNoOfEntries / InitialNoOfSearches defaults.
        Assert.True(sut.SimulateCommand.CanExecute(null));
        Assert.Equal(ProblemConstants.InitialNoOfEntries, sut.NoOfEntries);
        Assert.Equal(ProblemConstants.InitialNoOfSearches, sut.NoOfSearches);
    }

    [Theory]
    [InlineData("")]
    [InlineData("abc")]
    [InlineData("12.5")]
    public void Non_integer_entries_text_blocks_simulate(string text)
    {
        var sut = ViewModelFactory.Create();

        sut.NoOfEntriesText = text;

        Assert.False(sut.SimulateCommand.CanExecute(null));
    }

    [Theory]
    [ClassData(typeof(OutOfRangeEntriesData))]
    public void Out_of_range_entries_block_simulation_and_preserve_last_valid_value(int value)
    {
        var sut = ViewModelFactory.Create();

        sut.NoOfEntriesText = value.ToString();

        Assert.Multiple(
            () => Assert.False(sut.SimulateCommand.CanExecute(null)),
            () => Assert.Equal(ProblemConstants.InitialNoOfEntries, sut.NoOfEntries),
            () => Assert.Equal(new[] { ProblemConstants.OutOfRangeNoOfEntriesMsg },
                sut.GetErrors(nameof(MainViewModel.NoOfEntriesText)).Cast<string>()));
    }

    [Theory]
    [ClassData(typeof(InRangeEntriesData))]
    public void Inclusive_entry_boundaries_are_valid(int value)
    {
        var sut = ViewModelFactory.Create();

        sut.NoOfEntriesText = value.ToString();

        Assert.True(sut.SimulateCommand.CanExecute(null));
        Assert.Equal(value, sut.NoOfEntries);
    }

    [Theory]
    [InlineData("")]
    [InlineData("xyz")]
    public void Non_integer_searches_text_blocks_simulate(string text)
    {
        var sut = ViewModelFactory.Create();

        sut.NoOfSearchesText = text;

        Assert.False(sut.SimulateCommand.CanExecute(null));
    }

    [Theory]
    [ClassData(typeof(OutOfRangeSearchesData))]
    public void Out_of_range_searches_block_simulation_and_preserve_last_valid_value(int value)
    {
        var sut = ViewModelFactory.Create();

        sut.NoOfSearchesText = value.ToString();

        Assert.Multiple(
            () => Assert.False(sut.SimulateCommand.CanExecute(null)),
            () => Assert.Equal(ProblemConstants.InitialNoOfSearches, sut.NoOfSearches),
            () => Assert.Equal(new[] { ProblemConstants.OutOfRangeNoOfSearchesMsg },
                sut.GetErrors(nameof(MainViewModel.NoOfSearchesText)).Cast<string>()));
    }

    [Theory]
    [ClassData(typeof(InRangeSearchesData))]
    public void Inclusive_search_boundaries_are_valid(int value)
    {
        var sut = ViewModelFactory.Create();

        sut.NoOfSearchesText = value.ToString();

        Assert.True(sut.SimulateCommand.CanExecute(null));
        Assert.Equal(value, sut.NoOfSearches);
    }

    [Fact]
    public void Restoring_valid_input_re_enables_simulate()
    {
        var sut = ViewModelFactory.Create();
        sut.NoOfEntriesText = "abc";
        Assert.False(sut.SimulateCommand.CanExecute(null));

        sut.NoOfEntriesText = ProblemConstants.InitialNoOfEntries.ToString();

        Assert.True(sut.SimulateCommand.CanExecute(null));
        Assert.Equal(ProblemConstants.InitialNoOfEntries, sut.NoOfEntries);
    }

    [Fact]
    public void Valid_within_range_entries_updates_NoOfEntries()
    {
        var sut = ViewModelFactory.Create();
        var value = ProblemConstants.MinNoOfEntries + 1;

        sut.NoOfEntriesText = value.ToString();

        Assert.True(sut.SimulateCommand.CanExecute(null));
        Assert.Equal(value, sut.NoOfEntries);
    }

    [Fact]
    public void CanExecuteChanged_observes_updated_validity_on_failure_and_recovery()
    {
        var sut = ViewModelFactory.Create();
        var states = new List<bool>();
        sut.SimulateCommand.CanExecuteChanged += (_, _) => states.Add(sut.SimulateCommand.CanExecute(null));

        sut.NoOfEntriesText = "0";
        sut.NoOfEntriesText = ProblemConstants.MinNoOfEntries.ToString();

        Assert.Equal(new[] { false, true }, states);
    }

    [Fact]
    public void Invalid_input_does_not_end_an_active_simulation()
    {
        var sut = ViewModelFactory.Create();
        sut.IsSimulating = true;

        sut.NoOfEntriesText = "invalid";

        Assert.True(sut.IsSimulating);
        Assert.True(sut.CancelCommand.CanExecute(null));
        Assert.False(sut.SimulateCommand.CanExecute(null));
    }

    [Fact]
    public void Correcting_one_of_two_invalid_inputs_keeps_simulation_disabled()
    {
        var sut = ViewModelFactory.Create();
        sut.NoOfEntriesText = "0";
        sut.NoOfSearchesText = "invalid";

        sut.NoOfEntriesText = ProblemConstants.MinNoOfEntries.ToString();

        Assert.False(sut.SimulateCommand.CanExecute(null));
        Assert.True(sut.HasErrors);
        Assert.Empty(sut.GetErrors(nameof(MainViewModel.NoOfEntriesText)));
        Assert.Equal(new[] { ProblemConstants.InvalidNoOfSearchesMsg },
            sut.GetErrors(nameof(MainViewModel.NoOfSearchesText)).Cast<string>());

        sut.NoOfSearchesText = ProblemConstants.MinNoOfSearches.ToString();
        Assert.True(sut.SimulateCommand.CanExecute(null));
        Assert.False(sut.HasErrors);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void Blank_entries_report_the_required_message(string value)
    {
        var sut = ViewModelFactory.Create();

        sut.NoOfEntriesText = value;

        Assert.Equal(new[] { ProblemConstants.NullOrEmptyNoOfEntriesMsg },
            sut.GetErrors(nameof(MainViewModel.NoOfEntriesText)).Cast<string>());
        Assert.False(sut.SimulateCommand.CanExecute(null));
    }
}
