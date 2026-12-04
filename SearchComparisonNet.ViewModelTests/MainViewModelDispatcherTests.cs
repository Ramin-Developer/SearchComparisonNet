namespace SearchComparisonNet.ViewModelTests;

public class MainViewModelDispatcherTests
{
    [Fact]
    public Task SimulateCommand_transitions_IsSimulating_true_then_false() =>
        WpfSynchronizationContextFixture.RunAsync(async () =>
        {
            var states = new List<bool>();
            var sut = ViewModelFactory.Create();
            sut.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(MainViewModel.IsSimulating))
                    states.Add(sut.IsSimulating);
            };

            await sut.SimulateCommand.ExecuteAsync(null);

            Assert.Multiple(
                () => Assert.Equal(new[] { true, false }, states),
                () => Assert.False(sut.IsSimulating));
        });

    [Fact]
    public Task SimulateCommand_raises_result_properties_after_completion() =>
        WpfSynchronizationContextFixture.RunAsync(async () =>
        {
            var changed = new List<string?>();
            var sut = ViewModelFactory.Create();
            sut.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

            await sut.SimulateCommand.ExecuteAsync(null);

            Assert.Multiple(
                () => Assert.Contains(nameof(MainViewModel.LinearAvgNoOfIterations), changed),
                () => Assert.Contains(nameof(MainViewModel.BinaryAvgNoOfIterations), changed));
        });

    [Fact]
    public Task SimulateCommand_reports_progress_and_visibility_on_the_dispatcher_thread() =>
        WpfSynchronizationContextFixture.RunAsync(async () =>
        {
            var dispatcherThreadId = Environment.CurrentManagedThreadId;
            var workerThreadId = 0;
            var visibilityChanges = new System.Collections.Concurrent.ConcurrentQueue<(Visibility Value, int ThreadId)>();
            var progressChanges = new System.Collections.Concurrent.ConcurrentQueue<(double Value, int ThreadId)>();
            var linear = new FakeSearch { OnFindItem = () => Interlocked.CompareExchange(ref workerThreadId, Environment.CurrentManagedThreadId, 0) };
            var sut = ViewModelFactory.Create(out _, new FakeSearchComparison(linear, new FakeSearch()));
            sut.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(MainViewModel.ProgressBarVisibility))
                    visibilityChanges.Enqueue((sut.ProgressBarVisibility, Environment.CurrentManagedThreadId));
                if (e.PropertyName == nameof(MainViewModel.ProgressBarValue))
                    progressChanges.Enqueue((sut.ProgressBarValue, Environment.CurrentManagedThreadId));
            };

            await sut.SimulateCommand.ExecuteAsync(null);
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);

            Assert.Multiple(
                () => Assert.NotEqual(0, workerThreadId),
                () => Assert.NotEqual(dispatcherThreadId, workerThreadId),
                () => Assert.Equal([Visibility.Visible, Visibility.Hidden], visibilityChanges.Select(change => change.Value)),
                () => Assert.All(visibilityChanges, change => Assert.Equal(dispatcherThreadId, change.ThreadId)),
                () => Assert.Contains(progressChanges, change => change.Value == 100),
                () => Assert.All(progressChanges, change => Assert.Equal(dispatcherThreadId, change.ThreadId)),
                () => Assert.Equal(0, sut.ProgressBarValue));
        });
}
