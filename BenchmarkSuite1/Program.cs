// -----------------------------------------------------------------------
// Copyright (c) Microsoft Corporation.  All rights reserved.
// -----------------------------------------------------------------------

namespace SearchComparisonNet.Benchmarks;

internal sealed class Program
{
    // Assembly-wide discovery via BenchmarkSwitcher so the run_benchmark tooling can pass
    // --filter args to select specific benchmarks; still discovers every [Benchmark] type.
    private static void Main(string[] args) =>
        BenchmarkSwitcher.FromAssembly(typeof(Program).Assembly).Run(args);
}
