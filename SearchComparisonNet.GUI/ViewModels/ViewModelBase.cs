namespace SearchComparisonNet.GUI.ViewModels;

public class ViewModelBase : ObservableObject, INotifyDataErrorInfo
{
    private readonly Dictionary<string, string[]> _errors = [];

    public IEnumerable GetErrors(string? propertyName) =>
        string.IsNullOrEmpty(propertyName)
            ? (string[])[.. _errors.Values.SelectMany(errors => errors)]
            : _errors.TryGetValue(propertyName, out var errors) ? errors : [];

    public bool HasErrors => _errors.Count != 0;

    public event EventHandler<DataErrorsChangedEventArgs>? ErrorsChanged;

    protected void SetErrors(string propertyName, IEnumerable<string> messages)
    {
        var updated = messages.ToArray();
        var previous = _errors.TryGetValue(propertyName, out var existing) ? existing : [];
        if (previous.SequenceEqual(updated))
            return;

        if (updated.Length == 0)
            _errors.Remove(propertyName);
        else
            _errors[propertyName] = updated;

        OnPropertyChanged(nameof(HasErrors));
        ErrorsChanged?.Invoke(this, new DataErrorsChangedEventArgs(propertyName));
    }
}
