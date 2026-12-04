namespace SearchComparisonNet.ViewModelTests;

// These tests pin down the TargetValue -> TargetIndex behavior. The lookup is explicit: it runs
// via SearchCommand (the Search button / Enter key), not implicitly when TargetValue changes.
// The binary search used for the lookup is only assigned while a simulation runs, so tests
// that need a non-null lookup first execute SimulateCommand against a configured fake.
public class MainViewModelTargetValueTests
{
    private static MainViewModel CreateWithBinaryTargetIndex(int? targetIndex)
    {
        var binary = new FakeSearch(targetIndex: targetIndex);
        var comparison = new FakeSearchComparison(new FakeSearch(), binary);
        return ViewModelFactory.Create(out _, comparison);
    }

    [Fact]
    public void Target_index_is_null_before_any_simulation()
    {
        var sut = ViewModelFactory.Create();

        sut.TargetValue = 123;
        sut.SearchCommand.Execute(null);

        // No simulation has run, so BinarySearch is null and the search is a no-op.
        Assert.Null(sut.TargetIndex);
        Assert.False(sut.TargetIndexNotFound);
    }

    [Fact]
    public async Task Searching_after_simulation_resolves_target_index()
    {
        var sut = CreateWithBinaryTargetIndex(targetIndex: 7);
        await sut.SimulateCommand.ExecuteAsync(null);

        sut.TargetValue = 42;
        sut.SearchCommand.Execute(null);

        Assert.Equal(7, sut.TargetIndex);
        Assert.False(sut.TargetIndexNotFound);
    }

    [Theory]
    [InlineData(99)]
    [InlineData(-250)]
    public async Task Searching_forwards_target_value_unchanged(int targetValue)
    {
        var binary = new FakeSearch(targetIndex: 3);
        var comparison = new FakeSearchComparison(new FakeSearch(), binary);
        var sut = ViewModelFactory.Create(out _, comparison);
        await sut.SimulateCommand.ExecuteAsync(null);

        sut.TargetValue = targetValue;
        sut.SearchCommand.Execute(null);

        Assert.Equal(targetValue, binary.LastSearchedValue);
    }

    [Fact]
    public async Task Not_found_value_reports_minus_one_and_not_found_flag()
    {
        // The fake resolves every lookup to TargetIndex = null, i.e. "value absent from the dataset".
        var sut = CreateWithBinaryTargetIndex(targetIndex: null);
        await sut.SimulateCommand.ExecuteAsync(null);

        sut.TargetValue = 12345;
        sut.SearchCommand.Execute(null);

        Assert.Equal(-1, sut.TargetIndex);
        Assert.True(sut.TargetIndexNotFound);
        Assert.Equal("Not Found", sut.TargetIndexTooltip);
    }

    [Fact]
    public async Task Changing_target_value_clears_previous_not_found_state()
    {
        var sut = CreateWithBinaryTargetIndex(targetIndex: null);
        await sut.SimulateCommand.ExecuteAsync(null);
        sut.TargetValue = 12345;
        sut.SearchCommand.Execute(null);
        Assert.True(sut.TargetIndexNotFound);

        // Editing the value must clear the stale "Not found" feedback before the next search.
        sut.TargetValue = 999;

        Assert.False(sut.TargetIndexNotFound);
        Assert.Null(sut.TargetIndexTooltip);
    }

    [Fact]
    public async Task Search_command_requires_a_valid_target_and_completed_dataset()
    {
        var sut = ViewModelFactory.Create();

        // A valid target alone cannot run a search before a dataset exists.
        sut.TargetValue = 5;
        Assert.False(sut.SearchCommand.CanExecute(null));

        await sut.SimulateCommand.ExecuteAsync(null);
        sut.TargetValue = 5;
        Assert.True(sut.SearchCommand.CanExecute(null));

        // A new simulation disables search until its dataset and results are ready.
        sut.IsSimulating = true;
        Assert.False(sut.SearchCommand.CanExecute(null));
        sut.IsSimulating = false;
        Assert.True(sut.SearchCommand.CanExecute(null));

        sut.TargetValue = null;
        Assert.False(sut.SearchCommand.CanExecute(null));
    }

    [Fact]
    public async Task Search_command_notifies_when_simulation_state_changes()
    {
        var sut = CreateWithBinaryTargetIndex(targetIndex: 5);
        await sut.SimulateCommand.ExecuteAsync(null);
        sut.TargetValue = 5;
        var states = new List<bool>();
        sut.SearchCommand.CanExecuteChanged += (_, _) => states.Add(sut.SearchCommand.CanExecute(null));

        sut.IsSimulating = true;
        sut.IsSimulating = false;

        Assert.Equal([false, true], states);
    }
}
