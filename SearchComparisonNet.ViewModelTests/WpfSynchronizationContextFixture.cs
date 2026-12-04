namespace SearchComparisonNet.ViewModelTests;

internal static class WpfSynchronizationContextFixture
{
    public static async Task RunAsync(Func<Task> test)
    {
        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var shutdown = new CancellationTokenSource();
        var shutdownToken = shutdown.Token;
        var thread = new Thread(() =>
        {
            try
            {
                var dispatcher = Dispatcher.CurrentDispatcher;
                using var registration = shutdownToken.Register(() =>
                {
                    if (!dispatcher.HasShutdownStarted)
                        dispatcher.BeginInvokeShutdown(DispatcherPriority.Send);
                });
                SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(dispatcher));
                Exception? failure = null;
                dispatcher.BeginInvoke(async () =>
                {
                    try
                    {
                        await test();
                    }
                    catch (Exception ex)
                    {
                        failure = ex;
                    }
                    finally
                    {
                        dispatcher.BeginInvokeShutdown(DispatcherPriority.Background);
                    }
                });
                Dispatcher.Run();
                if (failure is null)
                    completion.TrySetResult();
                else
                    completion.TrySetException(failure);
            }
            catch (Exception ex)
            {
                completion.TrySetException(ex);
            }
        })
        { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();

        try
        {
            await completion.Task.WaitAsync(TimeSpan.FromSeconds(15), TestContext.Current.CancellationToken);
        }
        finally
        {
            if (!completion.Task.IsCompleted)
                shutdown.Cancel();
        }
    }
}
