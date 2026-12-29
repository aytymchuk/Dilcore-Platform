using FluentValidation;

namespace Dilcore.Blueprints.Contracts.EntityDefinitions;

public class FieldDefinitionDtoValidator : AbstractValidator<FieldDefinitionDto>
{
    private readonly int _currentDepth;

    public FieldDefinitionDtoValidator() : this(1)
    {
    }

    internal FieldDefinitionDtoValidator(int depth)
    {
        _currentDepth = depth;

        AddSchemaNameRules();
        AddDisplayNameRules();
        RuleFor(x => x.Description).MustBeDescription("Field description");
        AddTypeRules();
        AddRequiredNestedFieldsRule();
        AddForbiddenNestedFieldsRule();
        AddNestedFieldCollectionRules();
    }

    private void AddSchemaNameRules()
    {
        RuleFor(x => x.SchemaName)
            .MaximumLength(ValidationConstants.SchemaNameMaxLength)
            .WithMessage($"Field schema name must not exceed {ValidationConstants.SchemaNameMaxLength} characters.")
            .When(x => !string.IsNullOrWhiteSpace(x.SchemaName));
    }

    private void AddDisplayNameRules()
    {
        RuleFor(x => x.DisplayName)
            .NotEmpty()
            .WithMessage("Field display name is required.")
            .MinimumLength(ValidationConstants.DisplayNameMinLength)
            .WithMessage($"Field display name must be at least {ValidationConstants.DisplayNameMinLength} characters.")
            .MaximumLength(ValidationConstants.DisplayNameMaxLength)
            .WithMessage($"Field display name must not exceed {ValidationConstants.DisplayNameMaxLength} characters.")
            .Matches(ValidationConstants.AlphanumericRequiredPattern)
            .WithMessage("Field display name must contain at least one alphanumeric character.");
    }

    private void AddTypeRules()
    {
        RuleFor(x => x.Type)
            .NotEmpty()
            .WithMessage("Field type is required.")
            .Must(FieldDefinitionDto.AllowedTypes.Contains)
            .WithMessage(FormatInvalidTypeMessage);
    }

    private void AddRequiredNestedFieldsRule()
    {
        RuleFor(x => x.Fields)
            .NotEmpty()
            .WithMessage("Object and Array fields must contain at least one nested field.")
            .When(x => x.Type is FieldDefinitionDto.TypeObject or FieldDefinitionDto.TypeArray);
    }

    private void AddForbiddenNestedFieldsRule()
    {
        RuleFor(x => x.Fields)
            .Must(HasNoNestedFields)
            .WithMessage("Primitive field types must not have nested fields.")
            .When(x => x.Type is not (FieldDefinitionDto.TypeObject or FieldDefinitionDto.TypeArray));
    }

    private void AddNestedFieldCollectionRules()
    {
        When(HasNestedFields, AddNestedFieldRules);
    }

    private static bool HasNestedFields(FieldDefinitionDto field) =>
        field.Fields is { Count: > 0 };

    private static bool HasNoNestedFields(IReadOnlyCollection<FieldDefinitionDto>? fields) =>
        fields is null || fields.Count == 0;

    private static string FormatInvalidTypeMessage(FieldDefinitionDto field) =>
        $"Field type '{field.Type}' is not valid. Allowed: {string.Join(", ", FieldDefinitionDto.AllowedTypes)}.";

    private bool IsWithinNestingDepth(FieldDefinitionDto _) =>
        _currentDepth < ValidationConstants.MaxNestingDepth;

    private void AddNestedFieldRules()
    {
        RuleFor(x => x.Fields!.Count)
            .LessThanOrEqualTo(ValidationConstants.MaxFieldsPerLevel)
            .WithMessage($"A field must not have more than {ValidationConstants.MaxFieldsPerLevel} nested fields.");

        RuleFor(x => x)
            .Must(IsWithinNestingDepth)
            .WithMessage($"Field nesting depth must not exceed {ValidationConstants.MaxNestingDepth} levels.");

        AddRecursiveNestedFieldValidator();
    }

    private void AddRecursiveNestedFieldValidator()
    {
        if (_currentDepth < ValidationConstants.MaxNestingDepth)
        {
            RuleForEach(x => x.Fields)
                .SetValidator(new FieldDefinitionDtoValidator(_currentDepth + 1));
        }
    }
}