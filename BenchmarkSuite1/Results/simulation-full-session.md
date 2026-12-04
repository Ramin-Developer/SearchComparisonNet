# Full-session simulation overhead investigation

The [earlier loop-only investigation](simulation-runner-overhead.md) suggested that batching progress
policy checks could reduce runner overhead. This follow-up compares two **headless full-session
workloads**: production `SimulationRunner` and a benchmark-only variant that checks elapsed time and
the progress policy every 64 queries and on the final query. Both check cancellation per query and
invoke a synchronous progress sink when the policy reports. No production code was changed.

Each benchmark operation creates a fresh comparison and dataset via the production factory, generates
queries through `NextRandomNo`, and runs linear then binary searches over the same queries. Setup
compares iteration totals for both variants on identical inputs and verifies that each ends at 100%
progress. It does not establish equivalent timing, report frequency, or cancellation behavior under a
real cancellation. The later [seeded prepared-session investigation](seeded-simulation.md) complements
this historical unseeded measurement without changing its methodology.

## Setup

- Command (run twice): `dotnet run --project BenchmarkSuite1\BenchmarkSuite1.csproj -c Release --no-restore -- --filter '*SimulationFullSessionBenchmarks*'`
- BenchmarkDotNet 0.15.8, .NET SDK 11.0.100, .NET 10.0.15 x64 RyuJIT, workstation GC.
- Windows 11, Intel Core i7-14700K 3.40 GHz (20 physical cores, 28 logical processors).
- Two warmup and five measurement iterations per case; MemoryDiagnoser. Some outliers were removed
  by BenchmarkDotNet. Four workloads, each with production and batched variants; both runs completed
  all eight cases.
- 10,000 and 500,000 entries with 1,000 and 5,000 queries each. The 500,000/5,000 workload matches
  the application's default counts; the smaller cases are also within its allowed range.

## Results

Means in milliseconds per session. Delta is `(batched / production - 1) * 100`; negative is faster.
The error is BenchmarkDotNet's 99.9% confidence interval half-width, not a paired-difference interval.

| Entries | Queries | Run | Production mean +/- error | Batched mean +/- error | Delta |
|---:|---:|---:|---:|---:|---:|
| 10,000 | 1,000 | 1 | 1.611 +/- 0.032 | 1.589 +/- 0.038 | -1.4% |
| 10,000 | 1,000 | 2 | 1.598 +/- 0.012 | 1.574 +/- 0.031 | -1.5% |
| 10,000 | 5,000 | 1 | 7.492 +/- 0.108 | 7.353 +/- 0.110 | -1.9% |
| 10,000 | 5,000 | 2 | 7.505 +/- 0.056 | 7.307 +/- 0.070 | -2.6% |
| 500,000 | 1,000 | 1 | 79.627 +/- 18.993 | 89.495 +/- 2.787 | +12.4% |
| 500,000 | 1,000 | 2 | 79.651 +/- 10.476 | 77.679 +/- 5.779 | -2.5% |
| 500,000 | 5,000 | 1 | 385.609 +/- 56.332 | 374.644 +/- 60.031 | -2.8% |
| 500,000 | 5,000 | 2 | 352.661 +/- 17.818 | 360.316 +/- 34.846 | +2.2% |

Allocations were effectively identical in each pair (about 112 KB, 378 KB, 2,325 KB and 2,591 KB,
respectively). At default counts the apparent direction reversed between runs, and the large margins
are much wider than the observed differences. No reliable default-workload gain is established.
The small-dataset differences are modest compared with the earlier loop-only results; they are
exploratory observations rather than proof of a user-visible gain.

## Limitations and decision

The GUI's `Task.Run` scheduling, dispatcher queue, WPF bindings, data preview, and rendering are not
included; callbacks execute synchronously and do not simulate actual UI progress posting. Dataset
and probe generation use unseeded randomness, and BenchmarkDotNet runs variants in separate processes,
so timed sessions do not share identical datasets or queries. Each report uses a single machine,
short runs and independently measured means; especially the larger workloads were noisy. Different
progress-check frequencies can also change the number and timing of sink calls. These results are not
an end-to-end UI measurement or an exact isolated estimate of clock-check cost.

The candidate can defer a progress check by up to 63 queries, without a fixed time bound. Given the
uncertain full-session benefit and changed responsiveness, retain production behavior. A future
optimization would need an explicit progress-latency contract, deterministic cancellation/progress
tests, and UI-level measurement before adoption.
