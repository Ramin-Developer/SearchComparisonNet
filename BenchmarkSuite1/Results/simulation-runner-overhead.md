# SimulationRunner timing/progress-check overhead

This benchmark isolates `SimulationRunner`'s per-query elapsed-time and progress-policy checks from
search work. It compares the production runner with a benchmark-only loop that evaluates the clock and
progress policy every 64 queries (and on the final query), and with a lower-bound loop that performs
neither. All three variants check cancellation on every query. Benchmark setup verified that all
variants returned identical iteration totals. At the time of this measurement, datasets were unseeded;
the later [seeded prepared-session investigation](seeded-simulation.md) uses reproducible datasets.

## Reproduction and environment

- Command: `dotnet run --project BenchmarkSuite1\BenchmarkSuite1.csproj -c Release --no-restore -- --filter '*SimulationRunnerOverheadBenchmarks*'`
- BenchmarkDotNet 0.15.8; 2 warmups and 5 measured iterations per case; `MemoryDiagnoser` enabled.
- 1,000 generated search queries per operation, with 10,000- and 500,000-entry datasets and both
  binary and linear search. Twelve cases completed in about 1 minute 39 seconds.
- Windows 11, Intel Core i7-14700K 3.40 GHz, .NET SDK 11.0.100, .NET 10.0.15 x64 RyuJIT,
  workstation GC.
- This is a headless loop microbenchmark. It does not include WPF dispatch, UI update cost, dataset
  generation, or a full end-to-end simulation session. Only means are reproduced below; BenchmarkDotNet
  reported 99.9% confidence margins of 0.9%-20.8%, with the largest uncertainty in 500,000-entry
  linear search under the production runner.

## Results

Mean time per operation; lower is faster. Percentages compare the batched candidate against the
production runner for the same dataset and algorithm. The no-timing loop is a lower-bound comparison,
not an equivalent implementation.

| Entries | Algorithm | Production runner | Batched policy checks | No timing/policy | Batched vs production |
|---:|---|---:|---:|---:|---:|
| 10,000 | Binary | 53.94 us | 40.98 us | 40.18 us | -24.0% |
| 10,000 | Linear | 1,806.58 us | 1,346.25 us | 1,347.81 us | -25.5% |
| 500,000 | Binary | 85.38 us | 71.44 us | 70.48 us | -16.3% |
| 500,000 | Linear | 79,364.02 us | 67,483.05 us | 70,344.89 us | -15.0% |

All variants allocated about 31.25 KB per operation. The 500,000-entry linear production result was
noisy (99.9% margin 20.8% of its mean), and the batched result was faster than the no-timing lower
bound in this run; do not interpret those values as precise causal estimates. The other results also
come from one short run on one machine.

## Conclusion

The measurements indicate that per-query timing and progress-policy checks can be material in this
isolated loop, especially for small binary-search workloads. They do not establish an end-to-end
application speedup. Batching can defer progress-policy evaluation by as many as 63 queries, changing
progress responsiveness and timing behavior; preserving those semantics is not demonstrated by the
iteration-total check. No production change is proposed. If progress responsiveness is later identified
as an acceptable tradeoff, evaluate it with deterministic semantic tests and a full-session benchmark.
