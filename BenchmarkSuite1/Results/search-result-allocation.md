# Search result allocation investigation

Each production `FindItem` returns a new reference-type `SearchItem` through `ISearchItem` for every
query. `SimulationRunner` reads only its iteration count. This investigation compares that path with
a **benchmark-only prototype** returning an unboxed value result through a separate interface. The
prototype retains the same search algorithm and checks the same cancellation and progress policy on
each query; it does not change application code or the existing public interfaces.

## Method

- Run twice: `dotnet run --project BenchmarkSuite1\BenchmarkSuite1.csproj -c Release --no-restore -- --filter '*SearchResultAllocationBenchmarks*'`
- BenchmarkDotNet 0.15.8, 3 warmups and 8 measurement iterations per case, `MemoryDiagnoser`;
  some outliers were removed. All 8 cases completed in each run.
- .NET SDK 11.0.100, .NET 10.0.15 x64 RyuJIT, workstation GC; Windows 11
  (10.0.26300.10075), Intel Core i7-14700K 3.40 GHz, 20 physical cores, 28 logical processors.
- Prepared seeded datasets of 10,000 and 500,000 entries, with 5,000 seeded queries per operation.
  Linear and binary searches were measured separately. Setup, data generation, and copying the array
  are outside timed operations. The 500,000/5,000 counts are the application defaults.
- Setup compares target index, target value and iteration count for **every** seeded query, plus
  minimum and maximum integers and the first and last dataset values. It compares total iterations
  and final 100% progress for the two runners. It does not test real cancellation or intermediate
  progress timing. Each process prints SHA-256 fingerprints of native in-memory integer bytes; these
  matched between variants and runs, and matched the [previous seeded report](seeded-simulation.md).

## Results

Means in milliseconds per 5,000 searches, with BenchmarkDotNet's 99.9% confidence-interval
half-width; delta is `(candidate / production - 1) * 100`, calculated from displayed means. The
intervals are not paired-difference intervals. Separate processes ran the variants.

| Entries | Algorithm | Run | Production mean +/- error | Candidate mean +/- error | Delta |
|---:|---|---:|---:|---:|---:|
| 10,000 | Binary | 1 | 0.3251 +/- 0.0027 | 0.3141 +/- 0.0017 | -3.4% |
| 10,000 | Binary | 2 | 0.3291 +/- 0.0052 | 0.3164 +/- 0.0019 | -3.9% |
| 10,000 | Linear | 1 | 8.1281 +/- 0.0712 | 6.8574 +/- 0.0395 | -15.6% |
| 10,000 | Linear | 2 | 8.0563 +/- 0.0299 | 6.8411 +/- 0.0415 | -15.1% |
| 500,000 | Binary | 1 | 0.4917 +/- 0.0073 | 0.4783 +/- 0.0057 | -2.7% |
| 500,000 | Binary | 2 | 0.4857 +/- 0.0114 | 0.4681 +/- 0.0016 | -3.6% |
| 500,000 | Linear | 1 | 410.9189 +/- 5.2594 | 345.7531 +/- 16.4005 | -15.9% |
| 500,000 | Linear | 2 | 414.0984 +/- 5.3299 | 355.4615 +/- 29.4962 | -14.2% |

MemoryDiagnoser reported 160,000 bytes for the production operation in all cases except the second
500,000-entry linear run, which reported 172,336 bytes. The expected 160,000 bytes corresponds to
5,000 objects at 32 bytes each; the higher measurement is not explained by the result-object count.
It reported no managed allocation for the candidate in these measured operations. Preparing the
dataset and array is excluded from both measurements.

## Interpretation and next step

The prototype demonstrates that a value-returning search path can avoid these measured per-query
allocations. The faster candidate timings, especially for linear search, **cannot be attributed solely
to allocation removal**: the prototype uses separately implemented search loops and a different
interface, result type, runner, and array access path. JIT inlining, code generation, dispatch and
other differences could affect the outcome. These are single-machine, short, headless measurements
on one fixed seed; they do not prove an application or UI improvement. The prototype also does not
establish full API, cancellation, progress-timing or edge-case equivalence.

Changing `SearchItem` to a struct while keeping the existing `ISearchItem` return type would box it,
so it would not by itself remove the allocation. A production design would need an unboxed path that
preserves the existing public interface and fallback for other `ISearch` implementations, followed by
semantic tests and a more controlled comparison of actual production code, including full-session
and UI responsiveness measurements. No production optimization is adopted in this investigation.
