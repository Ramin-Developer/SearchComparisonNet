# Test coverage

Coverage uses Coverlet's cross-platform data collector (`coverlet.collector`), referenced by both
test projects and pinned in `Directory.Packages.props`.

## Current snapshot

Measured on 2026-12-04 from commit `5cd1c93`, in Debug on Windows, with SDK 11.0.100,
.NET 10.0.15 and Coverlet 10.1.1. All 285 tests passed: 146 kernel and 139 view-model tests.

| Scope | Lines covered | Branches covered |
|-------|---------------|------------------|
| Kernel test project, kernel assembly | 162/166 (97.6%) | 32/32 (100%) |
| View-model test project, GUI assembly | 249/354 (70.3%) | 94/114 (82.5%) |
| Combined kernel and GUI assemblies | 415/520 (79.8%) | 126/146 (86.3%) |

The combined figure unions kernel line hits across both projects rather than counting the kernel
assembly twice: the view-model tests execute the four `ProblemConstants` lines not hit by kernel
tests. Kernel branches were all reported covered by kernel tests. The GUI assembly includes WPF
and generated XAML code; its uncovered lines include app startup, DI registration and views, in
addition to a small-dataset preview branch and converter fallback paths. Benchmark and probe projects
are not included. Line and branch hits demonstrate execution, not correctness of assertions, and
do not replace UI, cancellation or responsiveness testing.

## How to regenerate

`global.json` selects Microsoft Testing Platform, which does not accept VSTest's `--collect`
option. The existing Coverlet collector is a VSTest collector, so use the following Windows
PowerShell commands from the repository root. They use the package version pinned in the repository
and run the test assemblies separately to avoid mixed-host instrumentation. The first command builds
and restores the solution; the collector path requires the restored package.

```powershell
dotnet build SearchComparisonNet.slnx -c Debug
$version = (Select-Xml -Path Directory.Packages.props -XPath "//PackageVersion[@Include='coverlet.collector']").Node.Version
$collector = Join-Path $env:USERPROFILE ".nuget\packages\coverlet.collector\$version\build\net10.0"
dotnet vstest SearchComparisonNet.Tests\bin\Debug\net10.0\SearchComparisonNet.Tests.dll --TestAdapterPath:$collector --collect:"XPlat Code Coverage" --ResultsDirectory:TestResults\coverage-kernel
dotnet vstest SearchComparisonNet.ViewModelTests\bin\Debug\net10.0-windows\SearchComparisonNet.ViewModelTests.dll --TestAdapterPath:$collector --collect:"XPlat Code Coverage" --ResultsDirectory:TestResults\coverage-viewmodel
```

Each run produces a `coverage.cobertura.xml` in a GUID-named subdirectory. Reports have overlapping
kernel coverage; combine hits by assembly, source file, line and branch when calculating totals,
rather than adding the reports' totals. Source paths can differ between reports, so normalize them
before merging. Generated WPF files may also appear in the GUI report. Results depend on build
configuration and collector settings, and should not be compared blindly with the snapshot below.

## Historical snapshot

This snapshot predates subsequent code and test changes, including removal of `SimulationResults`.
It is retained for comparison, not as current coverage. Measured over the then-current full suite
(185 tests: 115 Kernel + 70 ViewModel), all passing.

| Scope | Line coverage |
|-------|---------------|
| Core logic (Kernel + ViewModels, excluding the WPF shell) | **57.7%** (153/265) |
| Whole solution (including WPF views, converters, `App`, DI wiring) | **42.9%** (153/357) |

The behavioral units are essentially fully covered; the headline percentages are pulled down by
declaration-heavy or UI-shell types that are not unit-tested by design.

### Per-class line coverage

| Class | Line % | Notes |
|-------|-------:|-------|
| `Kernel.Models.DataGenerator` | 100% | data-generation invariants |
| `Kernel.Models.LinearSearch` | 100% | |
| `Kernel.Models.BinarySearch` | 100% | |
| `Kernel.Models.SearchComparisonFactory` (+ nested) | 100% | |
| `Kernel.Models.SearchItem` | 100% | |
| `Kernel.Models.DataParameters` | 100% | |
| `Kernel.Models.ProgressReportPolicy` | 100% | |
| `GUI.ViewModels.InputValidation` | 100% | FluentValidation rules |
| `GUI.ViewModels.ViewModelBase` | 100% | `INotifyDataErrorInfo` no-op contract |
| `GUI.ViewModels.MainViewModel` | 99% | simulation / cancel / validation flow |
| `Kernel.Models.SearchBase` | 40% | mostly the indexer setter / error paths |
| `Kernel.Models.ProblemConstants` | 13% | static constant/range declarations |
| `Kernel.Models.SimulationResults` | 0% | plain results DTO |
| WPF shell: `Views`, `UserControls`, `Converters`, `App`, `ServiceCollectionExtensions` | 0% | UI plumbing, not unit-tested by design |

### Historical test scope

At the time of this snapshot the WPF views/user controls, value converters, `App`, and DI registration
extension were not covered by unit tests. The suite has since gained converter and WPF dispatcher and
binding tests; regenerate coverage for a current assessment. See [`../TODO.md`](../TODO.md).
