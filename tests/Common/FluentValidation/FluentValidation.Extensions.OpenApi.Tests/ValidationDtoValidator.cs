namespace Dilcore.FluentValidation.Extensions.OpenApi.Tests;

internal class ValidationDtoValidator : AbstractValidator<ValidationDto>
{
    public ValidationDtoValidator()
    {
        RuleFor(x => x.Name).NotEmpty().Length(2, 100);
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(255);
        RuleFor(x => x.Age).InclusiveBetween(0, 150);
        RuleFor(x => x.PhoneNumber).Matches(@"^\+?[1-9]\d{1,14}$");
        RuleFor(x => x.StartDate).NotEmpty();
        RuleFor(x => x.Website).Must(uri => Uri.TryCreate(uri, UriKind.Absolute, out _));
    }
}
