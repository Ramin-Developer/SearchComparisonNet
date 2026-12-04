# Refactoring roadmap

Proposed follow-up work, ordered by priority. Each item is planned separately; the scope and
behavior changes should be confirmed during implementation and shipped through a focused pull
request. Estimates are relative, not commitments. See [TODO.md](TODO.md) for the historical
review backlog and completed-work record.

## 1. Validate kernel dataset inputs

**Status:** Complete ([#17](https://github.com/Ramin-Developer/search-comparison-net/pull/17)) | **Effort:** Medium

`DataParameters` now rejects nonpositive and overflowing entry counts on construction and assignment.
Its setter remains available for valid values, and `DataGenerator` captures a consistent count and
sampling bound. The kernel range is documented separately from the GUI limits; valid sampling retains
its exclusive upper bound.

**Validation:** Boundary and invalid-assignment tests were added; the solution build and all 281
kernel and view-model tests passed for #17.

## 2. Harden cancellation and progress lifetime

**Status:** Complete (this PR) | **Effort:** Medium

`MainViewModel` now discards the generated search references and preview when a run is cancelled or
fails, while preserving the last completed aggregate results and propagating failures. Progress
callbacks are scoped to their run and ignored after it finishes or a later run starts.

**Validation:** Tests cover cancellation during search, cleanup after search failure, preserved
completed aggregates, dispatcher-affine progress, and the final progress reset. The full view-model
suite passed.

## 3. Protect the shared dataset

**Status:** Planned | **Effort:** Medium

`IDataGenerator.Data` exposes a mutable array even though both search algorithms rely on the same
sorted dataset. Evaluate a read-only public surface with efficient internal access, including the
impact on existing callers and test fakes. Do not introduce copying or interface-based hot-loop
overhead without measuring it.

**Validation:** Test that consumers cannot mutate the shared dataset through the public API and
that both algorithms retain their results and iteration semantics. Benchmark any change affecting
search access and document compatibility implications.

## 4. Clarify input validation and search command state

**Status:** Planned | **Effort:** Small to medium

Input validation parses text repeatedly, while `CanSearch` checks the target but not dataset
availability. Simplify the validation path without changing valid input, messages, culture handling,
or preservation of the last valid value. Decide explicitly whether the search command should be
disabled before a dataset is available; this is a UX change, not merely a refactor.

**Validation:** Cover invalid input and recovery, range boundaries, culture-sensitive parsing,
command notifications and WPF bindings, including search availability before, during and after a run.

## 5. Measure simulation overhead

**Status:** Planned investigation | **Effort:** Measurement first

`SimulationRunner` reads the clock and evaluates the progress policy for every query. Benchmark
representative binary and linear workloads before proposing changes; do not assume that reducing
clock reads improves meaningful end-to-end performance. Any optimization must preserve timing,
progress and cancellation semantics.

**Validation:** Record reproducible baseline and candidate benchmark results, workload sizes,
environment and limitations. Add targeted semantic tests if a change is justified; otherwise record
the investigation as a no-op.

## 6. Reconcile package-management documentation

**Status:** Planned | **Effort:** Small

The historical entries in `TODO.md` state that `BenchmarkSuite1` opts out of central package
management, but the current project uses versions from `Directory.Packages.props`. Clarify the
historical wording without rewriting the audit trail or implying that the project currently opts out.

**Validation:** Check the wording against `BenchmarkSuite1.csproj` and `Directory.Packages.props`.
