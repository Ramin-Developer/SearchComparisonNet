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
            .Custom((text, context) =>
            {
                if (!int.TryParse(text, out var value))
                {
                    context.AddFailure(ProblemConstants.InvalidNoOfEntriesMsg);
                    return;
                }

                if (value < ProblemConstants.MinNoOfEntries || value > ProblemConstants.MaxNoOfEntries)
                    context.AddFailure(ProblemConstants.OutOfRangeNoOfEntriesMsg);
            });

        // NoOfEntries
        _ = RuleFor(vm => vm.NoOfEntries)
            .InclusiveBetween(ProblemConstants.MinNoOfEntries, ProblemConstants.MaxNoOfEntries)
            .WithMessage(ProblemConstants.OutOfRangeNoOfEntriesMsg);

        // NoOfSearchesText
        _ = RuleFor(vm => vm.NoOfSearchesText)
           .Cascade(CascadeMode.Stop)
           .NotNull().NotEmpty()
           .WithMessage(ProblemConstants.NullOrEmptyNoOfSearchesMsg)
           .Custom((text, context) =>
           {
               if (!int.TryParse(text, out var value))
               {
                   context.AddFailure(ProblemConstants.InvalidNoOfSearchesMsg);
                   return;
               }

               if (value < ProblemConstants.MinNoOfSearches || value > ProblemConstants.MaxNoOfSearches)
                   context.AddFailure(ProblemConstants.OutOfRangeNoOfSearchesMsg);
           });

        // NoOfSearches
        _ = RuleFor(vm => vm.NoOfSearches)
            .InclusiveBetween(ProblemConstants.MinNoOfSearches, ProblemConstants.MaxNoOfSearches)
            .WithMessage(ProblemConstants.OutOfRangeNoOfSearchesMsg);
    }
}
