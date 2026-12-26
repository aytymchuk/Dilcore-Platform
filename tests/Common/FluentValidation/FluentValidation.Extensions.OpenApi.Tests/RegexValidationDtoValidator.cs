namespace Dilcore.FluentValidation.Extensions.OpenApi.Tests;

internal class RegexValidationDtoValidator : AbstractValidator<RegexValidationDto>
{
    public RegexValidationDtoValidator()
    {
        RuleFor(x => x.Email).SetValidator(new EmailValidator<RegexValidationDto>());
    }
}
