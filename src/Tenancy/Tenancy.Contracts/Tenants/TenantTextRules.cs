using FluentValidation;

namespace Dilcore.Tenancy.Contracts.Tenants;

/// <summary>
/// The rules for a tenant's name and description, the same when it is created and when it is changed.
/// </summary>
public static class TenantTextRules
{
    private const int MinNameLength = 2;
    private const int MaxNameLength = 100;
    private const int MaxDescriptionLength = 500;

    public static IRuleBuilderOptions<T, string> TenantName<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty()
            .WithMessage("Name is required")
            .MinimumLength(MinNameLength)
            .WithMessage($"Name must be at least {MinNameLength} characters")
            .MaximumLength(MaxNameLength)
            .WithMessage($"Name must not exceed {MaxNameLength} characters")
            .Matches("[a-zA-Z0-9]")
            .WithMessage("Name must contain at least one alphanumeric character");

    public static IRuleBuilderOptions<T, string?> TenantDescription<T>(this IRuleBuilder<T, string?> rule) =>
        rule.MaximumLength(MaxDescriptionLength)
            .WithMessage($"Description must not exceed {MaxDescriptionLength} characters");
}