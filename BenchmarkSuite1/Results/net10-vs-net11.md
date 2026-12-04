# .NET 10 vs .NET 11 benchmark comparison

Run on 2026-12-02 against commit `49766fae7ece452863b7b37828b5fa26ea71773d`. This is an exploratory runtime comparison, not an upgrade or a C# 15 comparison.

A [quieter-environment rerun](net10-vs-net11-quiet.md) is available alongside this initial run.

## Setup

- Windows 11, Intel Core i7-14700K (20 cores, 28 logical processors), 64 GB RAM.
- .NET SDK 11.0.100; .NET 10.0.15 and .NET 11.0.0, x64 RyuJIT, workstation GC.
- BenchmarkDotNet 0.16.0-preview.2; 3 warmup and 5 measurement iterations per case; 72 cases completed in 11 minutes 23 seconds. BenchmarkDotNet removed some upper outliers.
- The kernel remained targeted to .NET 10; the benchmark's generated executables ran on their indicated runtimes. This measures the runtime effect on the existing implementation, not a fully retargeted build.
- BenchmarkDotNet 0.15.8 did not recognize .NET 11. For this run only, its version was changed to 0.16.0-preview.2 and the class-level `SimpleJob` and Visual Studio `CPUUsageDiagnoser` attributes were removed. The diagnoser is incompatible with the preview's exporter API. `MemoryDiagnoser` on data generation remained enabled. These temporary changes were restored afterwards.
- Command, after the temporary changes above: `dotnet run --project BenchmarkSuite1\BenchmarkSuite1.csproj -c Release -f net10.0 -- --filter '*' --runtimes net10.0 net11.0 --warmupCount 3 --iterationCount 5 --join --exporters markdown csv json --artifacts BenchmarkDotNet.Artifacts\Net10-vs-Net11`.

## Interpretation

Most observed differences are small. At 500,000 entries, production binary search was 0.7% slower, production linear search was 3.6% faster, data generation was 4.1% faster, and the full session was 4.6% slower on .NET 11. The session's measurement errors were large, so those results do not establish a reliable overall speedup or regression. Data generation allocated 2,258.65 KB per operation on both runtimes in this run.

This was one short run on one machine. Other applications were closed during the run, so machine conditions were not consistent throughout. Datasets use an unseeded `Random`, so separately launched cases do not use identical datasets. Differences, particularly the 17.1% progress-reporting result at 100,000 entries, should be retested under consistent conditions before attributing them to the runtime. Progress callbacks run headlessly, not through the WPF dispatcher; the session benchmark also excludes UI plumbing.

The `ObservableCollectionIndexer` labels in the original binary and linear search benchmarks are historical: they invoked production search, which already used an array. The methods have since been renamed `ProductionSearch`. The binary `RawArray` case, now named `RecursiveArraySearch`, uses a separate recursive algorithm; the linear `RawArray` case is now `DirectArrayLoop`. Neither isolates an indexer cost. Ratios in the raw joined CSV use BenchmarkDotNet's joined baseline and **are not runtime-to-runtime ratios**; the table below pairs each method and parameter with itself across runtimes instead.

## Results

Times are mean microseconds per benchmark operation. Delta is `(NET 11 / NET 10 - 1) * 100`; negative is faster. Entry counts refer to dataset size; cancellation uses sessions per operation. The accompanying CSV preserves BenchmarkDotNet's measurement errors, standard deviations, GC and allocation columns.

| Benchmark | Parameter | .NET 10 (us) | .NET 11 (us) | Delta |
|---|---:|---:|---:|---:|
| Binary production search | 10,000 | 39.161 | 39.098 | -0.2% |
| Binary production search | 100,000 | 55.167 | 56.015 | +1.5% |
| Binary production search | 500,000 | 69.748 | 70.213 | +0.7% |
| Binary recursive RawArray | 10,000 | 33.425 | 35.086 | +5.0% |
| Binary recursive RawArray | 100,000 | 46.194 | 48.777 | +5.6% |
| Binary recursive RawArray | 500,000 | 64.843 | 61.085 | -5.8% |
| Linear production search | 10,000 | 1,339.471 | 1,351.498 | +0.9% |
| Linear production search | 100,000 | 13,648.755 | 13,719.390 | +0.5% |
| Linear production search | 500,000 | 70,823.860 | 68,275.370 | -3.6% |
| Linear RawArray | 10,000 | 1,037.071 | 1,025.135 | -1.2% |
| Linear RawArray | 100,000 | 10,174.440 | 10,175.105 | 0.0% |
| Linear RawArray | 500,000 | 51,640.508 | 51,428.676 | -0.4% |
| GenerateData | 10,000 | 119.249 | 118.220 | -0.9% |
| GenerateData | 100,000 | 1,322.755 | 1,290.436 | -2.4% |
| GenerateData | 500,000 | 6,436.044 | 6,172.218 | -4.1% |
| Simulation RunSession | 10,000 | 8,451.067 | 8,543.981 | +1.1% |
| Simulation RunSession | 100,000 | 83,703.000 | 83,548.109 | -0.2% |
| Simulation RunSession | 500,000 | 371,117.725 | 388,103.580 | +4.6% |
| Progress NoReporting | 10,000 | 6,965.732 | 7,060.785 | +1.4% |
| Progress NoReporting | 100,000 | 70,996.925 | 70,207.375 | -1.1% |
| Progress NoReporting | 500,000 | 367,752.860 | 361,619.600 | -1.7% |
| Progress ReportEveryIteration | 10,000 | 7,659.089 | 7,564.077 | -1.2% |
| Progress ReportEveryIteration | 100,000 | 89,516.247 | 74,202.675 | -17.1% |
| Progress ReportEveryIteration | 500,000 | 358,139.260 | 350,893.825 | -2.0% |
| Progress ReportThrottled | 10,000 | 7,846.571 | 7,793.424 | -0.7% |
| Progress ReportThrottled | 100,000 | 76,166.768 | 75,860.689 | -0.4% |
| Progress ReportThrottled | 500,000 | 360,627.800 | 360,256.800 | -0.1% |
| Progress ReportTimeThrottled | 10,000 | 7,929.638 | 7,919.316 | -0.1% |
| Progress ReportTimeThrottled | 100,000 | 76,142.954 | 76,792.882 | +0.9% |
| Progress ReportTimeThrottled | 500,000 | 352,542.180 | 347,533.350 | -1.4% |
| Parallelism Sequential | 500,000 | 69,074.520 | 70,661.932 | +2.3% |
| Parallelism Concurrent | 500,000 | 72,064.145 | 68,279.390 | -5.3% |
| Cancellation CreateDisposeOnly | 1,000 sessions | 3.052 | 3.024 | -0.9% |
| Cancellation CreateDisposeOnly | 10,000 sessions | 30.506 | 30.679 | +0.6% |
| Cancellation CreateCancelDispose_NoException | 1,000 sessions | 51.112 | 50.421 | -1.4% |
| Cancellation CreateCancelDispose_NoException | 10,000 sessions | 502.397 | 501.967 | -0.1% |
