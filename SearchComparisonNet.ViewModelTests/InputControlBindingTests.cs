using SearchComparisonNet.GUI.UserControls;
using System.Windows.Controls;
using System.Windows.Data;

namespace SearchComparisonNet.ViewModelTests;

public class InputControlBindingTests
{
    [Fact]
    public Task Editing_input_updates_the_view_model_and_shows_validation_errors() =>
        WpfSynchronizationContextFixture.RunAsync(async () =>
        {
            var application = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            try
            {
                application.Resources.MergedDictionaries.Add(new ResourceDictionary
                {
                    Source = new Uri("pack://application:,,,/SearchComparisonNet.GUI;component/Views/MyDictionary.xaml")
                });
                var sut = ViewModelFactory.Create();
                var control = new InputControl { DataContext = sut };
                var grid = Assert.IsType<Grid>(control.Content);
                var entries = grid.Children.OfType<TextBox>().Single(box =>
                    BindingOperations.GetBinding(box, TextBox.TextProperty)?.Path.Path == nameof(MainViewModel.NoOfEntriesText));
                var searches = grid.Children.OfType<TextBox>().Single(box =>
                    BindingOperations.GetBinding(box, TextBox.TextProperty)?.Path.Path == nameof(MainViewModel.NoOfSearchesText));
                await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);

                entries.Text = "0";
                await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                Assert.Equal("0", sut.NoOfEntriesText);
                Assert.False(sut.SimulateCommand.CanExecute(null));
                Assert.Equal(ProblemConstants.OutOfRangeNoOfEntriesMsg, Assert.Single(Validation.GetErrors(entries)).ErrorContent);

                entries.Text = "123456";
                searches.Text = "invalid";
                await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                Assert.Equal(123456, sut.NoOfEntries);
                Assert.Equal("123456", entries.Text);
                Assert.False(Validation.GetHasError(entries));
                Assert.Equal(ProblemConstants.InvalidNoOfSearchesMsg, Assert.Single(Validation.GetErrors(searches)).ErrorContent);
                Assert.False(sut.SimulateCommand.CanExecute(null));

                searches.Text = ProblemConstants.MinNoOfSearches.ToString();
                await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                Assert.False(Validation.GetHasError(searches));
                Assert.True(sut.SimulateCommand.CanExecute(null));
            }
            finally
            {
                application.Shutdown();
            }
        });
}
