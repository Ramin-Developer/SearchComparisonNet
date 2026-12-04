namespace SearchComparisonNet.Tests;

// Output-invariant coverage for the production DataGenerator. The generator uses an unseeded
// Random, so these assertions target seed-independent invariants (count, range, ordering,
// uniqueness) rather than exact values. DataParameters fixes MinValue = 0 and
// MaxValue = 5 * NoOfEntries - 1, so the sampling domain always fits NoOfEntries distinct values.
public class DataGeneratorTests
{
    private static DataGenerator CreateGenerator(int noOfEntries) =>
        new(new DataParameters(noOfEntries));

    [Theory]
    [ClassData(typeof(ValidEntryCountData))]
    public void Generates_exactly_the_requested_number_of_entries(int noOfEntries)
    {
        var generator = CreateGenerator(noOfEntries);

        Assert.Equal(noOfEntries, generator.Data.Count);
    }

    [Theory]
    [ClassData(typeof(ValidEntryCountData))]
    public void All_values_fall_within_the_sampling_range(int noOfEntries)
    {
        var generator = CreateGenerator(noOfEntries);

        // Values come from offsets in [0, domainSize), so every value is in [MinValue, MaxValue).
        Assert.All(generator.Data, value => Assert.InRange(value, generator.MinValue, generator.MaxValue - 1));
    }

    [Theory]
    [ClassData(typeof(ValidEntryCountData))]
    public void Values_are_strictly_ascending_and_unique(int noOfEntries)
    {
        var data = CreateGenerator(noOfEntries).Data;

        // Ascending + distinct-count-equals-length together imply the sequence is strictly increasing.
        Assert.Multiple(
            () => Assert.Equal((int[])[.. data.OrderBy(value => value)], data),
            () => Assert.Equal(data.Count, data.Distinct().Count()));
    }

    [Fact]
    public void Single_element_dataset_has_one_in_range_value()
    {
        var generator = CreateGenerator(noOfEntries: 1);

        Assert.Multiple(
            () => Assert.Single(generator.Data),
            () => Assert.InRange(generator.Data[0], generator.MinValue, generator.MaxValue - 1));
    }

    [Fact]
    public void Generated_data_cannot_be_mutated_through_its_public_view()
    {
        var generator = CreateGenerator(noOfEntries: 10);
        var originalValues = generator.Data.ToArray();
        var mutableInterface = Assert.IsType<IList<int>>(generator.Data, exactMatch: false);

        Assert.Throws<NotSupportedException>(() => mutableInterface[0] = -1);
        Assert.Equal(originalValues, generator.Data);
    }

    [Fact]
    public void Seeded_generators_produce_repeatable_datasets_and_probe_sequences()
    {
        var parameters = new DataParameters(100);
        var first = new DataGenerator(parameters, new Random(54321), CancellationToken.None);
        var second = new DataGenerator(parameters, new Random(54321), CancellationToken.None);
        var different = new DataGenerator(parameters, new Random(54322), CancellationToken.None);
        var firstProbes = Enumerable.Range(0, 100).Select(_ => first.NextRandomNo()).ToArray();
        var secondProbes = Enumerable.Range(0, 100).Select(_ => second.NextRandomNo()).ToArray();

        Assert.Equal(first.Data, second.Data);
        Assert.Equal(firstProbes, secondProbes);
        Assert.False(first.Data.SequenceEqual(different.Data));
    }

    [Fact]
    public void Already_cancelled_token_prevents_dataset_creation()
    {
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        var exception = Assert.Throws<OperationCanceledException>(() =>
            new DataGenerator(new DataParameters(5_000), cancellation.Token));

        Assert.Equal(cancellation.Token, exception.CancellationToken);
    }

    [Fact]
    public void Factory_forwards_cancellation_to_dataset_creation()
    {
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        var exception = Assert.Throws<OperationCanceledException>(() =>
            new SearchComparisonFactory().Create(5_000, cancellation.Token));

        Assert.Equal(cancellation.Token, exception.CancellationToken);
    }

    [Theory]
    [InlineData(2)]
    [InlineData(1)]
    public void Cancellation_during_sampling_stops_before_generation_returns(int noOfEntries)
    {
        using var cancellation = new CancellationTokenSource();
        var random = new CancellingRandom(cancellation);

        var exception = Assert.Throws<OperationCanceledException>(() =>
            new DataGenerator(new DataParameters(noOfEntries), random, cancellation.Token));

        Assert.Equal(cancellation.Token, exception.CancellationToken);
        Assert.Equal(1, random.Calls);
    }

    public static TheoryData<int> RandomProbeCounts => [1, 10, 1_000];

    [Theory]
    [MemberData(nameof(RandomProbeCounts))]
    public void NextRandomNo_stays_within_the_sampling_range(int noOfEntries)
    {
        var generator = CreateGenerator(noOfEntries);

        var probes = Enumerable.Range(0, 1_000).Select(_ => generator.NextRandomNo());

        Assert.All(probes, value => Assert.InRange(value, generator.MinValue, generator.MaxValue - 1));
    }

    private sealed class CancellingRandom(CancellationTokenSource cancellation) : Random
    {
        public int Calls { get; private set; }

        public override int Next(int minValue, int maxValue)
        {
            Calls++;
            cancellation.Cancel();
            return minValue;
        }
    }
}
