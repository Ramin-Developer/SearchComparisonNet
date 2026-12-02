namespace SearchComparisonNet.GUI.ViewModels;

public class InputValidation : AbstractValidator<MainViewModel>
{
    #region Constructor

    public InputValidation() => ValidationRules();

    #endregion Constructor

    private void ValidationRules()
    {
        // NoOfEntriesText
        _ = RuleFor(vm => vm.NoOfEntriesText)
            .Cascade(CascadeMode.Stop)
            .NotNull().NotEmpty()
            .WithMessage(ProblemConstants.NullOrEmptyNoOfEntriesMsg)
            .Must(noOfEntriesText => int.TryParse(noOfEntriesText, out _))
            .WithMessage(ProblemConstants.InvalidNoOfEntriesMsg)
            .Must(noOfEntriesText => int.TryParse(noOfEntriesText, out var value)
                && value >= ProblemConstants.MinNoOfEntries && value <= ProblemConstants.MaxNoOfEntries)
            .WithMessage(ProblemConstants.OutOfRangeNoOfEntriesMsg);

        // NoOfEntries
        _ = RuleFor(vm => vm.NoOfEntries)
            .InclusiveBetween(ProblemConstants.MinNoOfEntries, ProblemConstants.MaxNoOfEntries)
            .WithMessage(ProblemConstants.OutOfRangeNoOfEntriesMsg);

        // NoOfSearchesText
        _ = RuleFor(vm => vm.NoOfSearchesText)
           .Cascade(CascadeMode.Stop)
           .NotNull().NotEmpty()
           .WithMessage(ProblemConstants.NullOrEmptyNoOfSearchesMsg)
           .Must(noOfSearchesText => int.TryParse(noOfSearchesText, out _))
           .WithMessage(ProblemConstants.InvalidNoOfSearchesMsg)
           .Must(noOfSearchesText => int.TryParse(noOfSearchesText, out var value)
               && value >= ProblemConstants.MinNoOfSearches && value <= ProblemConstants.MaxNoOfSearches)
           .WithMessage(ProblemConstants.OutOfRangeNoOfSearchesMsg);

        // NoOfSearches
        _ = RuleFor(vm => vm.NoOfSearches)
            .InclusiveBetween(ProblemConstants.MinNoOfSearches, ProblemConstants.MaxNoOfSearches)
            .WithMessage(ProblemConstants.OutOfRangeNoOfSearchesMsg);
    }
}
