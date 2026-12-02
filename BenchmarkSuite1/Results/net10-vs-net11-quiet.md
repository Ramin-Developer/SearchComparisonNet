# .NET 10 vs .NET 11: quieter-environment rerun

This repeats the [initial comparison](net10-vs-net11.md) on 2026-12-02 with the same machine, SDK, runtimes, benchmark source, temporary BenchmarkDotNet 0.16.0-preview.2 setup and command, except the artifacts path was `BenchmarkDotNet.Artifacts\Net10-vs-Net11-quiet`. The user reported closing other applications before the run, leaving Task Manager, Notepad++ and two Explorer windows open, with roughly 2% CPU usage. This is a reported condition, not continuous monitoring.

All 72 cases completed in 11 minutes 24 seconds: 36 on .NET 10.0.15 and 36 on .NET 11.0.0, using three warmups and five measured iterations per case. The [raw CSV](net10-vs-net11-quiet.csv) retains reported errors, standard deviations, allocations and GC statistics. The joined CSV's Ratio column is not a runtime-to-runtime ratio.

## Findings

At 500,000 entries, .NET 11 produced a 0.7% higher mean for production binary search, 1.3% lower for production linear search, 3.2% lower for data generation, and 0.1% higher for the full simulation session. These are exploratory observations, not proof of a statistically significant difference or an overall performance improvement. The first run's 17.1% lower mean for report-every-iteration at 100,000 entries did not repeat: the quieter run showed a 3.0% higher mean. This illustrates why individual results should not be attributed to the runtime without further testing.

The dataset generator is unseeded, so individual runtime processes do not use identical datasets. Results also use a single machine and a small number of iterations, with normal system activity still possible. The UI dispatcher is not included in the headless progress and session benchmarks. This compares the same existing .NET 10-targeted kernel under the two runtimes, not a fully retargeted application or C# 15 code. See the initial report for further limitations, historical benchmark naming and the temporary setup required to reproduce the run.

## Paired results

Times are mean microseconds per benchmark operation; delta is `(NET 11 / NET 10 - 1) * 100`, with negative values faster. Entry counts refer to dataset size; cancellation uses sessions per operation.

| Benchmark | Parameter | .NET 10 (us) | .NET 11 (us) | Delta |
|---|---:|---:|---:|---:|
| Binary production search | 10,000 | 39.735 | 39.557 | -0.4% |
| Binary production search | 100,000 | 56.343 | 56.259 | -0.1% |
| Binary production search | 500,000 | 69.846 | 70.300 | +0.7% |
| Binary recursive RawArray | 10,000 | 33.480 | 32.637 | -2.5% |
| Binary recursive RawArray | 100,000 | 47.662 | 50.623 | +6.2% |
| Binary recursive RawArray | 500,000 | 64.873 | 64.216 | -1.0% |
| Linear production search | 10,000 | 1,339.732 | 1,332.470 | -0.5% |
| Linear production search | 100,000 | 13,985.417 | 13,872.036 | -0.8% |
| Linear production search | 500,000 | 68,649.773 | 67,752.566 | -1.3% |
| Linear RawArray | 10,000 | 1,020.351 | 1,023.677 | +0.3% |
| Linear RawArray | 100,000 | 10,267.046 | 10,248.721 | -0.2% |
| Linear RawArray | 500,000 | 51,568.466 | 51,680.246 | +0.2% |
| GenerateData | 10,000 | 119.323 | 119.621 | +0.2% |
| GenerateData | 100,000 | 1,334.131 | 1,281.538 | -3.9% |
| GenerateData | 500,000 | 6,345.692 | 6,142.323 | -3.2% |
| Simulation RunSession | 10,000 | 8,525.675 | 8,636.928 | +1.3% |
| Simulation RunSession | 100,000 | 82,789.693 | 82,788.457 | 0.0% |
| Simulation RunSession | 500,000 | 368,872.400 | 369,108.700 | +0.1% |
| Progress NoReporting | 10,000 | 6,921.995 | 6,880.313 | -0.6% |
| Progress NoReporting | 100,000 | 69,621.587 | 69,775.125 | +0.2% |
| Progress NoReporting | 500,000 | 369,542.620 | 357,138.900 | -3.4% |
| Progress ReportEveryIteration | 10,000 | 7,675.649 | 7,620.132 | -0.7% |
| Progress ReportEveryIteration | 100,000 | 71,999.046 | 74,159.974 | +3.0% |
| Progress ReportEveryIteration | 500,000 | 354,711.380 | 351,801.750 | -0.8% |
| Progress ReportThrottled | 10,000 | 7,831.138 | 7,914.186 | +1.1% |
| Progress ReportThrottled | 100,000 | 76,663.066 | 75,803.931 | -1.1% |
| Progress ReportThrottled | 500,000 | 359,858.580 | 352,208.960 | -2.1% |
| Progress ReportTimeThrottled | 10,000 | 7,699.354 | 7,846.955 | +1.9% |
| Progress ReportTimeThrottled | 100,000 | 75,522.680 | 75,389.506 | -0.2% |
| Progress ReportTimeThrottled | 500,000 | 360,888.450 | 350,563.580 | -2.9% |
| Parallelism Sequential | 500,000 | 71,273.511 | 71,290.290 | 0.0% |
| Parallelism Concurrent | 500,000 | 67,583.212 | 70,733.629 | +4.7% |
| Cancellation CreateDisposeOnly | 1,000 sessions | 3.063 | 3.036 | -0.9% |
| Cancellation CreateDisposeOnly | 10,000 sessions | 29.964 | 30.267 | +1.0% |
| Cancellation CreateCancelDispose_NoException | 1,000 sessions | 49.410 | 49.706 | +0.6% |
| Cancellation CreateCancelDispose_NoException | 10,000 sessions | 509.549 | 505.126 | -0.9% |
