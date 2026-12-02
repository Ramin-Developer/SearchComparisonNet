# Refactoring roadmap

Proposed follow-up work, ordered by priority. Each item is planned separately; the scope and
behavior changes should be confirmed during implementation and shipped through a focused pull
request. Estimates are relative, not commitments. See [TODO.md](TODO.md) for the historical
review backlog and completed-work record.

## 1. Validate kernel dataset inputs

**Status:** Planned | **Effort:** Medium

`DataParameters` accepts mutable, unchecked counts, and calculating `MaxEntryValue` can overflow.
Define the kernel's supported domain independently of the GUI's input limits, and reject invalid
counts explicitly before allocation or sampling. Consider making the parameters immutable, while
assessing compatibility for external callers. Preserve the existing valid sampling range and
exclusive upper-bound behavior.

**Validation:** Cover zero, negative, overflow and accepted boundary values; verify existing valid
generation, ordering and cancellation behavior. Document any public API change.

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
