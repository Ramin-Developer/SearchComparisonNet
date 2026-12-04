# WPF simulation responsiveness baseline

This measures the **current production implementation**, not the benchmark-only batched candidate.
A separate probe opens the actual `MainView`, with the production view model, bindings, factory,
progress handling, and default inputs (500,000 entries and 5,000 searches). It runs one warmup and
five measured simulations. It does not change application code.

## Method

Run in an interactive Windows desktop session:

```powershell
dotnet run --project WpfResponsivenessProbe\WpfResponsivenessProbe.csproj -c Release
```

A background task waits 10 ms, posts an input-priority operation to the WPF dispatcher, waits for it
to execute, and repeats while the simulation runs. The measured queue delay is the elapsed time
between posting and execution. Thus the effective sampling interval is at least 10 ms plus timer,
scheduling, and dispatch delays; only one probe is outstanding at a time. P95 uses the nearest-rank
method per run. Session time is elapsed time around `SimulateCommand.ExecuteAsync`. The probe also
records `ProgressBarValue` property-change notifications and their elapsed times, including the final
reset to zero. Repeated assignments of an unchanged value do not trigger a notification.

The window and WPF bindings are active, but the probe does not synthesize mouse or keyboard input,
measure rendering or input-to-photon latency, or report progress callback enqueue times. It samples
only short points in time, so pauses between samples can be missed; thread scheduling, other
applications, and instrumentation also influence the results. Progress timestamps do not prove
when pixels were displayed. This is a baseline rather than a comparison with an optimized version.

## Results

Measured on 2026-12-04 on Windows 11, Intel Core i7-14700K, .NET SDK 11.0.100 and .NET 10.0.15,
Release build. One interactive session; no isolation or continuous monitoring of background load.

| Run | Session (ms) | Samples | Queue p95 (ms) | Queue max (ms) | Progress notifications (elapsed ms:value) |
|---:|---:|---:|---:|---:|---|
| 1 | 734.43 | 46 | 0.28 | 0.52 | 213.7:27.9%, 413.4:55.5%, 613.4:83.3%, 728.1:100%, 731.9:0% |
| 2 | 703.49 | 43 | 0.22 | 0.33 | 219.1:28.6%, 419.0:57.8%, 619.1:88.3%, 698.6:100%, 701.6:0% |
| 3 | 698.73 | 44 | 0.23 | 0.66 | 211.7:29.9%, 411.5:58.9%, 611.7:88.5%, 694.4:100%, 697.3:0% |
| 4 | 704.48 | 44 | 0.53 | 1.17 | 212.3:28.5%, 412.2:58.6%, 612.9:87.3%, 700.0:100%, 702.9:0% |
| 5 | 720.47 | 43 | 4.01 | 6.00 | 211.3:26.3%, 411.5:55.6%, 611.4:84.7%, 716.2:100%, 718.9:0% |

For this small sample, progress changes were observed at roughly 200 ms intervals, followed by 100%
and the reset. Input-priority probe queue delays were generally short, with a higher tail in run 5.
This does not prove a latency bound, identify the cause of the variation, or establish that 100% was
visibly rendered before reset. It does not support a claim that batched checks improve or worsen WPF
responsiveness. Production behavior remains unchanged.
