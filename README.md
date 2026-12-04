# SearchComparisonNet

[![CI](https://github.com/Ramin-Developer/search-comparison-net/actions/workflows/ci.yml/badge.svg)](https://github.com/Ramin-Developer/search-comparison-net/actions/workflows/ci.yml)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](LICENSE.txt)
[![.NET 10](https://img.shields.io/badge/.NET-10-512BD4)](https://dotnet.microsoft.com/download/dotnet/10.0)

A .NET 10 WPF application that compares the efficiency of **linear search** and **binary search**
over a generated, sorted integer dataset. It runs many randomized lookups with each strategy and
reports the average number of iterations and elapsed time side by side, with a WPF UI for driving
simulations and inspecting results.

## What it does

- Generates a sorted dataset of a configurable size (No. of Entries) in the background. Cancel
  can stop dataset generation as well as an active search simulation.
- Runs the same pre-generated random search values (No. of Searches) through both linear and
  binary strategies over the same dataset.
- Reports average iterations and milliseconds per search. Timings exclude query generation but
  include loop, progress, and cancellation-check overhead; they are illustrative, not rigorous
  microbenchmarks. Results are formatted for display without rounding the measured totals first.
- Supports a single on-demand lookup for a specific target value, showing its index (or `-1` with a
  "Not Found" hint when the value is absent).
- Shows a compact preview of the generated collection (first, middle, and last values).
- Validates input as it is entered: entries must be between 10,000 and 50,000,000 and searches
  between 1,000 and 500,000, inclusive. Invalid input shows an error and disables simulation.

The kernel's `DataParameters` accepts entry counts from 1 through 429,496,729 inclusive, independently
of the GUI limits. Invalid counts throw `ArgumentOutOfRangeException` on construction or assignment;
large valid counts still require sufficient memory. The sampling upper bound remains exclusive.
`IDataGenerator.Data` exposes the generated values as an `IReadOnlyList<int>`; callers cannot mutate
the dataset through that public view.

## Prerequisites

- [.NET 11 SDK](https://dotnet.microsoft.com/download/dotnet/11.0), version 11.0.100 or a later
  servicing patch in the 11.0.1xx feature band. `global.json` selects the latest installed patch
  in that band and excludes prerelease SDKs; update it deliberately to move to a newer band.
- [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0) to run the WPF
  application and tests. The projects still target .NET 10 and use its default C# 14.
- Windows (the GUI targets `net10.0-windows`)
- Visual Studio 2026 **or** any editor with C# support

## Solution layout

| Project | Description |
| --- | --- |
| `SearchComparisonNet.Kernel` | Core search algorithms (`LinearSearch`, `BinarySearch`), data generation, and shared models/interfaces. No UI dependencies. |
| `SearchComparisonNet.GUI` | WPF (MVVM) front end. Uses CommunityToolkit.Mvvm, FluentValidation, and Microsoft.Extensions.DependencyInjection. |
| `SearchComparisonNet.Tests` | Unit tests for the Kernel (algorithms, data generation, edge cases). |
| `SearchComparisonNet.ViewModelTests` | Unit tests for the GUI view models, converters, and validation. |
| `BenchmarkSuite1` | BenchmarkDotNet performance benchmarks for the search and data-generation paths. |
| `WpfResponsivenessProbe` | Manual probe for WPF dispatcher responsiveness during a simulation. |

## Tech stack

- **.NET 10** (`net10.0` / `net10.0-windows`)
- **WPF** with the MVVM pattern
- **xUnit v3** for tests, **BenchmarkDotNet** for benchmarks
- Central Package Management (`Directory.Packages.props`); shared build settings in
  `Directory.Build.props` (`Nullable`, `ImplicitUsings`, warnings-as-errors)

## Build, test, and run

From the repository root:

```powershell
# Restore and build the whole solution
dotnet build SearchComparisonNet.slnx

# Run all tests
dotnet test SearchComparisonNet.slnx

# Run the WPF application
dotnet run --project SearchComparisonNet.GUI
```

> The solution can also be opened directly in Visual Studio 2026 via `SearchComparisonNet.slnx`.

## Contributing

This repository follows the shared tooling and editor baseline from
https://github.com/Ramin-Developer/developer-workflow. Those workflow-alignment changes are
implemented in the repo-level `.editorconfig`, `.gitignore`, and `.vscode/settings.json` files,
while the project-specific .NET solution and application code remain intact.

All changes—including documentation-only changes—go through pull requests into `main` rather than
being pushed directly. Each change ships on its own focused branch. See
[`ROADMAP.md`](ROADMAP.md) for planned follow-up work, [`TODO.md`](TODO.md) for the historical
review backlog and completed work, and [`docs/review/solution-review.md`](docs/review/solution-review.md)
for the standing code review.

## License

This project is licensed under the [MIT License](LICENSE.txt).
