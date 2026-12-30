using Dilcore.Blueprints.Core.Features.EntityDefinitions;
using Dilcore.Blueprints.Core.Features.EntityDefinitions.Behaviors;
using Dilcore.Blueprints.Core.Features.EntityDefinitions.Create;
using Dilcore.Blueprints.Core.Features.EntityDefinitions.Update;
using Dilcore.Blueprints.Domain;

namespace Dilcore.Blueprints.Core.Tests.Features.EntityDefinitions.Behaviors;

public class ValidateFieldSchemaNamesBehaviorTests
{
    private ValidateFieldSchemaNamesBehavior<CreateEntityDefinitionCommand> _createBehavior = null!;
    private ValidateFieldSchemaNamesBehavior<UpdateEntityDefinitionCommand> _updateBehavior = null!;
    private bool _nextCalled;

    private Task<Result<EntityDefinition>> NextAsync(CancellationToken cancellationToken)
    {
        _nextCalled = true;
        return Task.FromResult(Result.Ok(new EntityDefinition { DisplayName = "Test" }));
    }

    [SetUp]
    public void Setup()
    {
        _createBehavior = new ValidateFieldSchemaNamesBehavior<CreateEntityDefinitionCommand>();
        _updateBehavior = new ValidateFieldSchemaNamesBehavior<UpdateEntityDefinitionCommand>();
        _nextCalled = false;
    }

    [Test]
    public async Task Handle_WhenFieldsHaveValidSchemaNames_ShouldCallNext()
    {
        // Arrange
        var command = new CreateEntityDefinitionCommand
        {
            DisplayName = "Test",
            Fields = [new FieldDefinitionParameters { DisplayName = "Name", Type = "string", SchemaName = "firstName" }]
        };

        // Act
        var result = await _createBehavior.Handle(command, NextAsync, CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        _nextCalled.ShouldBeTrue();
    }

    [Test]
    public async Task Handle_WhenFieldSchemaNameIsNullOrEmpty_ShouldCallNext()
    {
        // Arrange
        var command = CreateBlankSchemaNameCommand();

        // Act
        var result = await _createBehavior.Handle(command, NextAsync, CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        _nextCalled.ShouldBeTrue();
    }

    [TestCase("type")]
    [TestCase("id")]
    [TestCase("eTag")]
    public async Task Handle_WhenFieldSchemaNameIsReserved_ShouldReturnReservedErrorMessage(string schemaName)
    {
        // Arrange
        var command = new CreateEntityDefinitionCommand
        {
            DisplayName = "Test",
            Fields = [new FieldDefinitionParameters { DisplayName = "Field", Type = "string", SchemaName = schemaName }]
        };

        // Act
        var result = await _createBehavior.Handle(command, NextAsync, CancellationToken.None);

        // Assert
        result.IsFailed.ShouldBeTrue();
        result.Errors.ShouldHaveSingleItem().Message.ShouldBe($"Field schema name '{schemaName}' is reserved and cannot be used.");
        _nextCalled.ShouldBeFalse();
    }

    [TestCase("123schemaName")]
    [TestCase("123")]
    [TestCase("!!!")]
    public async Task Handle_WhenFieldSchemaNameNormalizesToInvalid_ShouldReturnValidationError(string schemaName)
    {
        // Arrange
        var command = new CreateEntityDefinitionCommand
        {
            DisplayName = "Test",
            Fields = [new FieldDefinitionParameters { DisplayName = "Field", Type = "string", SchemaName = schemaName }]
        };

        // Act
        var result = await _createBehavior.Handle(command, NextAsync, CancellationToken.None);

        // Assert
        result.IsFailed.ShouldBeTrue();
        result.Errors.ShouldHaveSingleItem().Message.ShouldContain(schemaName);
        _nextCalled.ShouldBeFalse();
    }

    [Test]
    public async Task Handle_WhenFieldSchemaNameExceedsMaxLength_ShouldReturnValidationError()
    {
        // Arrange
        var schemaName = "a" + new string('a', EntityDefinitionLimits.SchemaNameMaxLength);
        var command = new CreateEntityDefinitionCommand
        {
            DisplayName = "Test",
            Fields = [new FieldDefinitionParameters { DisplayName = "Field", Type = "string", SchemaName = schemaName }]
        };

        // Act
        var result = await _createBehavior.Handle(command, NextAsync, CancellationToken.None);

        // Assert
        result.IsFailed.ShouldBeTrue();
        _nextCalled.ShouldBeFalse();
    }

    [TestCase("camelCase")]
    [TestCase("phone-number")]
    [TestCase("my-custom-schema")]
    public async Task Handle_WhenFieldSchemaNameIsNormalizableToValid_ShouldCallNext(string schemaName)
    {
        // Arrange
        var command = new CreateEntityDefinitionCommand
        {
            DisplayName = "Test",
            Fields = [new FieldDefinitionParameters { DisplayName = "Field", Type = "string", SchemaName = schemaName }]
        };

        // Act
        var result = await _createBehavior.Handle(command, NextAsync, CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        _nextCalled.ShouldBeTrue();
    }

    [Test]
    public async Task Handle_WhenNestedFieldHasInvalidSchemaName_ShouldReturnValidationError()
    {
        // Arrange
        var command = CreateNestedInvalidSchemaCommand();

        // Act
        var result = await _createBehavior.Handle(command, NextAsync, CancellationToken.None);

        // Assert
        result.IsFailed.ShouldBeTrue();
        var error = result.Errors.ShouldHaveSingleItem().ShouldBeOfType<ValidationError>();
        error.Message.ShouldContain("123city");
        error.Path.ShouldBe("fields[0].fields[0]");
        _nextCalled.ShouldBeFalse();
    }

    [Test]
    public async Task Handle_WhenUpdateCommandHasInvalidFieldSchemaName_ShouldReturnValidationError()
    {
        // Arrange
        var command = new UpdateEntityDefinitionCommand
        {
            Id = Guid.NewGuid(),
            ETag = 1,
            Fields = [new FieldDefinitionParameters { DisplayName = "Field", Type = "string", SchemaName = "123invalid" }]
        };

        // Act
        var result = await _updateBehavior.Handle(command, NextAsync, CancellationToken.None);

        // Assert
        result.IsFailed.ShouldBeTrue();
        result.Errors.ShouldHaveSingleItem().Message.ShouldContain("123invalid");
        _nextCalled.ShouldBeFalse();
    }

    [Test]
    public async Task Handle_WhenUpdateCommandHasValidFields_ShouldCallNext()
    {
        // Arrange
        var command = new UpdateEntityDefinitionCommand
        {
            Id = Guid.NewGuid(),
            ETag = 1,
            Fields = [new FieldDefinitionParameters { DisplayName = "Name", Type = "string", SchemaName = "firstName" }]
        };

        // Act
        var result = await _updateBehavior.Handle(command, NextAsync, CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        _nextCalled.ShouldBeTrue();
    }

    [Test]
    public async Task Handle_WhenFieldsAreEmpty_ShouldCallNext()
    {
        // Arrange
        var command = new CreateEntityDefinitionCommand
        {
            DisplayName = "Test",
            Fields = []
        };

        // Act
        var result = await _createBehavior.Handle(command, NextAsync, CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        _nextCalled.ShouldBeTrue();
    }

    private static CreateEntityDefinitionCommand CreateBlankSchemaNameCommand()
    {
        return new CreateEntityDefinitionCommand
        {
            DisplayName = "Test",
            Fields =
            [
                new FieldDefinitionParameters { DisplayName = "Name", Type = "string", SchemaName = null },
                new FieldDefinitionParameters { DisplayName = "Age", Type = "number", SchemaName = "" },
                new FieldDefinitionParameters { DisplayName = "Email", Type = "string", SchemaName = "   " }
            ]
        };
    }

    private static CreateEntityDefinitionCommand CreateNestedInvalidSchemaCommand()
    {
        return new CreateEntityDefinitionCommand
        {
            DisplayName = "Test",
            Fields =
            [
                new FieldDefinitionParameters
                {
                    DisplayName = "Address",
                    Type = "object",
                    SchemaName = "address",
                    Fields =
                    [
                        new FieldDefinitionParameters { DisplayName = "City", Type = "string", SchemaName = "123city" }
                    ]
                }
            ]
        };
    }
}