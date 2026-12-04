# Seeded prepared-session simulation investigation

This complements the [unseeded full-session benchmark](simulation-full-session.md). It prepares a
production `DataGenerator` and query array before timing, then measures linear and binary searches
using the production runner or the same benchmark-only 64-query batched candidate as the full-session
benchmark. Generation, copying and fingerprinting are outside the timed operation. This is not a
full-session or WPF measurement; the original benchmark still creates fresh unseeded inputs inside
each operation.

`SearchWorkload` now seeds dataset generation with 54321 and the independent query generator with
12345. It is also used by the search, parallelism, progress and runner-overhead benchmarks: their
future results use seeded data, unlike their historical results. The production public constructor
continues to use unseeded randomness. A fixed seed does not guarantee identical results on all runtime
versions or architectures; compare the printed fingerprints when reproducing a run.

## Method and verification

- Command (run twice): `dotnet run --project BenchmarkSuite1\BenchmarkSuite1.csproj -c Release --no-restore -- --filter '*SeededSimulationBenchmarks*'`
- BenchmarkDotNet 0.15.8, SDK 11.0.100, .NET 10.0.15 x64 RyuJIT, workstation GC; Windows 11
  (10.0.26300.10075), Intel Core i7-14700K 3.40 GHz, 20 physical cores, 28 logical processors.
- Two warmup and five measurement iterations; MemoryDiagnoser. All eight cases completed in each
  run. BenchmarkDotNet removed some outliers.
- Setup runs both policies for each search against the same inputs and rejects differing aggregate
  iteration totals or final progress other than 100%. It prints the totals and SHA-256 fingerprints of
  the sorted `int` dataset and query arrays. Fingerprints hash their native in-memory bytes; this
  machine is little-endian. Compare outputs for each parameter combination across benchmark processes;
  the benchmark does not automatically compare logs between processes.

The fingerprints below matched for production and batched cases in separately launched processes in
both runs. The totals below were also identical between the two processes in the second run; each
process checked both policies. These checks do not prove equal intermediate progress notifications,
real-cancellation behavior, or individual search results.

| Entries | Queries | Dataset SHA-256 | Query SHA-256 | Linear iterations | Binary iterations |
|---:|---:|---|---|---:|---:|
| 10,000 | 1,000 | `3AF163C4D8E92838EB8A8CA8FD3314C49E11CE61C51B72866166136C03AD4DFF` | `4E5C03CFE10DC01C2ACE301F81A829A80A8EB25BF10F26906EF977D6B310F6A1` | 4,808,092 | 13,951 |
| 10,000 | 5,000 | `3AF163C4D8E92838EB8A8CA8FD3314C49E11CE61C51B72866166136C03AD4DFF` | `2E36D3690DC776AB998A33EEFD612DCA63BDB86BCBD759BEEA945F55CC0209BE` | 24,800,015 | 69,757 |
| 500,000 | 1,000 | `D54B72624A1F4ECC0748FEA0E837B6C17B0ADB51048DFC652AAC3F674A22172A` | `B19BCC33AEAC54D832CA46E0ADCF9504D12DC210F1BCA5C67D01E3142F5EC902` | 242,620,564 | 19,533 |
| 500,000 | 5,000 | `D54B72624A1F4ECC0748FEA0E837B6C17B0ADB51048DFC652AAC3F674A22172A` | `576C0A4ADC79362FEE07EC9A9838397EB650BE79605D0CD1A609F031D63B6298` | 1,251,202,928 | 97,658 |

## Timings

Mean milliseconds per prepared session, plus/minus BenchmarkDotNet's 99.9% confidence interval
half-width. Delta is `(batched / production - 1) * 100`, calculated from the displayed means; these
are independently measured processes, not paired-difference confidence intervals.

| Entries | Queries | Run | Production mean +/- error | Batched mean +/- error | Delta |
|---:|---:|---:|---:|---:|---:|
| 10,000 | 1,000 | 1 | 1.674 +/- 0.022 | 1.680 +/- 0.031 | +0.4% |
| 10,000 | 1,000 | 2 | 1.630 +/- 0.031 | 1.926 +/- 0.076 | +18.2% |
| 10,000 | 5,000 | 1 | 8.754 +/- 0.176 | 7.108 +/- 0.060 | -18.8% |
| 10,000 | 5,000 | 2 | 8.411 +/- 0.144 | 8.260 +/- 0.066 | -1.8% |
| 500,000 | 1,000 | 1 | 84.176 +/- 25.557 | 73.811 +/- 11.488 | -12.3% |
| 500,000 | 1,000 | 2 | 78.118 +/- 28.264 | 73.738 +/- 6.064 | -5.6% |
| 500,000 | 5,000 | 1 | 366.417 +/- 43.395 | 361.853 +/- 17.920 | -1.2% |
| 500,000 | 5,000 | 2 | 382.269 +/- 71.933 | 369.291 +/- 28.238 | -3.4% |

Both policies allocated 62.5 KB per 1,000-query operation and 312.5 KB per 5,000-query operation in
these measurements. Means varied considerably between separate runs even with identical inputs; the
large-workload margins were broad, and the unexpectedly large changes in smaller cases reinforce that
these short runs are exploratory. Fixed input removes one source of variation, not JIT, scheduling,
thermal or other environmental variation. A single fixed seed also cannot characterize the distribution
of production workloads.

## Decision

Do not change production progress behavior based on these results. The batched candidate can delay a
progress check by up to 63 queries, and synchronous headless callbacks do not measure dispatcher or
rendered UI latency. The default-count differences are small relative to uncertainty. An optimization
would require an explicit responsiveness contract, deterministic progress/cancellation tests, broader
workload sampling and a comparable UI-level measurement.
