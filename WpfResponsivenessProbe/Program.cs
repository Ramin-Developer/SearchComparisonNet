using SearchComparisonNet.GUI.ViewModels;
using SearchComparisonNet.GUI.Views;
using SearchComparisonNet.Kernel.Models;
using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Threading;

namespace WpfResponsivenessProbe;

internal static class Program
{
    private const int Repetitions = 5;
    private static readonly TimeSpan _probeInterval = TimeSpan.FromMilliseconds(10);

    [STAThread]
    private static int Main()
    {
        var application = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        application.Resources.MergedDictionaries.Add(new ResourceDictionary
        {
            Source = new Uri("pack://application:,,,/SearchComparisonNet.GUI;component/Views/MyDictionary.xaml")
        });
        var viewModel = new MainViewModel(new SearchComparisonFactory());
        var window = new MainView(viewModel);
        var exitCode = 0;
        window.Show();
        window.Dispatcher.BeginInvoke(async () =>
        {
            try
            {
                await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                await Measure(viewModel);
                for (var i = 1; i <= Repetitions; i++)
                {
                    var result = await Measure(viewModel);
                    Console.WriteLine($"Run {i}: session={result.SessionMs:F2} ms, samples={result.Samples}, " +
                        $"input-priority queue p95={result.P95Ms:F2} ms, max={result.MaxMs:F2} ms");
                    Console.WriteLine($"  Progress (elapsed ms:value): {result.Progress}");
                }
            }
            catch (Exception exception)
            {
                Console.Error.WriteLine(exception);
                exitCode = 1;
            }
            finally
            {
                window.Close();
                application.Shutdown();
            }
        });
        application.Run();
        return exitCode;
    }

    private static async Task<Measurement> Measure(MainViewModel viewModel)
    {
        var delays = new List<double>();
        var progress = new List<string>();
        var started = Stopwatch.GetTimestamp();
        var active = true;
        void OnPropertyChanged(object? sender, PropertyChangedEventArgs args)
        {
            if (args.PropertyName == nameof(MainViewModel.ProgressBarValue))
                progress.Add($"{Stopwatch.GetElapsedTime(started).TotalMilliseconds:F1}:{viewModel.ProgressBarValue:F1}%");
        }

        viewModel.PropertyChanged += OnPropertyChanged;
        using var stop = new CancellationTokenSource();
        var dispatcher = Dispatcher.CurrentDispatcher;
        var probe = Task.Run(async () =>
        {
            while (true)
            {
                try
                {
                    await Task.Delay(_probeInterval, stop.Token);
                }
                catch (OperationCanceledException) when (stop.IsCancellationRequested)
                {
                    return;
                }

                var postedAt = Stopwatch.GetTimestamp();
                await dispatcher.InvokeAsync(() =>
                {
                    if (active)
                        delays.Add(Stopwatch.GetElapsedTime(postedAt).TotalMilliseconds);
                }, DispatcherPriority.Input).Task;
            }
        });
        try
        {
            started = Stopwatch.GetTimestamp();
            await viewModel.SimulateCommand.ExecuteAsync(null);
            var elapsed = Stopwatch.GetElapsedTime(started).TotalMilliseconds;
            active = false;
            if (!viewModel.IsSearchEnabled)
                throw new InvalidOperationException("The simulation did not complete successfully.");
            stop.Cancel();
            await probe;
            if (delays.Count == 0)
                throw new InvalidOperationException("No dispatcher delay samples were collected.");
            delays.Sort();
            return new Measurement(elapsed, delays.Count, delays[(int)Math.Ceiling(delays.Count * 0.95) - 1], delays[^1], string.Join(", ", progress));
        }
        finally
        {
            active = false;
            stop.Cancel();
            await probe;
            viewModel.PropertyChanged -= OnPropertyChanged;
        }
    }

    private sealed record Measurement(double SessionMs, int Samples, double P95Ms, double MaxMs, string Progress);
}
