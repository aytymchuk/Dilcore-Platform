using FluentValidation;

namespace Dilcore.Blueprints.Contracts.EntityDefinitions;

internal static class TextRuleExtensions
{
    public static IRuleBuilderOptions<T, string?> MustBeName<T>(this IRuleBuilder<T, string?> rule, string property) =>
        rule
            .MinimumLength(ValidationConstants.DisplayNameMinLength)
            .WithMessage($"{property} must be at least {ValidationConstants.DisplayNameMinLength} characters.")
            .MaximumLength(ValidationConstants.DisplayNameMaxLength)
            .WithMessage($"{property} must not exceed {ValidationConstants.DisplayNameMaxLength} characters.")
            .Matches(ValidationConstants.AlphanumericRequiredPattern)
            .WithMessage($"{property} must contain at least one alphanumeric character.");

    public static IRuleBuilderOptions<T, string?> MustBeDescription<T>(
        this IRuleBuilder<T, string?> rule, string property) =>
        rule
            .MaximumLength(ValidationConstants.DescriptionMaxLength)
            .WithMessage($"{property} must not exceed {ValidationConstants.DescriptionMaxLength} characters.");
}