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

**Status:** Planned | **Effort:** Medium

`MainViewModel` retains generated searches if a run is cancelled after dataset creation. Posted
progress callbacks may also arrive after a run resets its progress; first reproduce or rule out
that ordering with a controlled dispatcher test. Release failed or cancelled run state and prevent
stale callbacks from affecting a later run when warranted, while preserving completed-run results
and error propagation.

**Validation:** Use deterministic dispatcher tests for cancellation after generation, failure,
late progress, and retry. Confirm successful runs and existing progress notifications remain intact.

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

**Status:** Investigation complete; no production change | **Effort:** Measurement first

A headless BenchmarkDotNet comparison found that a benchmark-only variant batching timing/progress
policy checks every 64 queries ran 15%-26% faster than the production runner in the measured cases.
The 500,000-entry linear case was noisy, and these loop-only results do not establish an end-to-end
application speedup. Batching may delay progress evaluation by up to 63 queries, so no production
optimization is proposed without a decision to accept that UX tradeoff and tests for the altered
progress semantics.

**Results:** [SimulationRunner overhead report](BenchmarkSuite1/Results/simulation-runner-overhead.md)
contains the workloads, environment, means, uncertainty, methodology and limitations.

## 6. Reconcile package-management documentation

**Status:** Planned | **Effort:** Small

The historical entries in `TODO.md` state that `BenchmarkSuite1` opts out of central package
management, but the current project uses versions from `Directory.Packages.props`. Clarify the
historical wording without rewriting the audit trail or implying that the project currently opts out.

**Validation:** Check the wording against `BenchmarkSuite1.csproj` and `Directory.Packages.props`.
