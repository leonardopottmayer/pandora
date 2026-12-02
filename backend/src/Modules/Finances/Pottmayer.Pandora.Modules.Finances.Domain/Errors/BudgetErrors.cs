using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Finances.Domain.Errors;

public static class BudgetErrors
{
    public static Error InvalidAmount =>
        Error.Validation("Budgets.InvalidAmount", "The budget must be greater than zero.");

    public static Error NotExpenseCategory =>
        Error.Validation("Budgets.NotExpenseCategory", "Only an expense category takes a budget.");
}
