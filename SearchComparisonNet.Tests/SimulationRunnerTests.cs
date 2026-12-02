namespace SearchComparisonNet.Tests;

public sealed class SimulationRunnerTests
{
    [Fact]
    public void Run_completes_all_iterations_and_sums_NoOfIterations()
    {
        var search = new FakeSearch(noOfIterations: 3);
        int[] queries = [1, 2, 3, 4, 5, 6, 7, 8, 9, 10];

        var result = SimulationRunner.Run(search, queries, token: TestContext.Current.CancellationToken);

        Assert.Equal(10, search.FindItemCallCount);
        Assert.Equal(30.0, result.TotalNoOfIterations);
        Assert.True(result.ElapsedTime >= TimeSpan.Zero);
    }

    [Fact]
    public void Run_preserves_elapsed_precision_and_converts_average_to_milliseconds()
    {
        var clock = new ManualTimeProvider();
        var search = new FakeSearch { OnFindItem = () => clock.Advance(TimeSpan.FromTicks(1234)) };

        var result = SimulationRunner.Run(search, new[] { 10, 20 }, clock, token: TestContext.Current.CancellationToken);

        Assert.Equal(TimeSpan.FromTicks(2468), result.ElapsedTime);
        Assert.Equal(0.1234, result.AverageMilliseconds(2), 8);
        Assert.Throws<ArgumentOutOfRangeException>(() => result.AverageMilliseconds(0));
    }

    [Fact]
    public void Run_reports_progress_and_reaches_100_percent()
    {
        var search = new FakeSearch();
        var reported = new List<double>();
        var progress = new SynchronousProgress(reported.Add);

        SimulationRunner.Run(search, new[] { 1, 2, 3, 4, 5 }, progress,
            token: TestContext.Current.CancellationToken);

        Assert.NotEmpty(reported);
        Assert.Equal(100.0, reported[^1]);
    }

    [Fact]
    public void Run_with_already_cancelled_token_throws_before_searching()
    {
        var search = new FakeSearch();
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        Assert.Throws<OperationCanceledException>(() => SimulationRunner.Run(search, new[] { 1 }, token: cts.Token));
        Assert.Equal(0, search.FindItemCallCount);
    }

    [Fact]
    public void Run_honors_cancellation_requested_mid_run()
    {
        using var cts = new CancellationTokenSource();
        var search = new FakeSearch { OnFindItem = cts.Cancel };

        Assert.Throws<OperationCanceledException>(() => SimulationRunner.Run(search, new[] { 1, 2 }, token: cts.Token));
        Assert.Equal(1, search.FindItemCallCount);
    }

    [Fact]
    public void Run_null_search_throws_ArgumentNullException() =>
        Assert.Throws<ArgumentNullException>(() => SimulationRunner.Run(null!, new[] { 1 }, token: TestContext.Current.CancellationToken));

    [Fact]
    public void Run_null_queries_throws_ArgumentNullException() =>
        Assert.Throws<ArgumentNullException>(() => SimulationRunner.Run(new FakeSearch(), null!, token: TestContext.Current.CancellationToken));

    [Fact]
    public void Run_empty_queries_throws_ArgumentOutOfRangeException() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => SimulationRunner.Run(new FakeSearch(), Array.Empty<int>(), token: TestContext.Current.CancellationToken));

    private sealed class ManualTimeProvider : TimeProvider
    {
        private long _timestamp;
        public override long TimestampFrequency => TimeSpan.TicksPerSecond;
        public override long GetTimestamp() => _timestamp;
        public void Advance(TimeSpan duration) => _timestamp += duration.Ticks;
    }

    private sealed class SynchronousProgress(Action<double> onReport) : IProgress<double>
    {
        public void Report(double value) => onReport(value);
    }
}
