using Dilcore.Blueprints.Core.Features.EntityDefinitions.AddReference;
using Dilcore.Blueprints.Core.Features.EntityDefinitions.Behaviors;
using Dilcore.Blueprints.Core.Features.EntityDefinitions.Create;
using Dilcore.Blueprints.Core.Features.EntityDefinitions.Delete;
using Dilcore.Blueprints.Core.Features.EntityDefinitions.RemoveReference;
using Dilcore.Blueprints.Core.Features.EntityDefinitions.Update;
using Dilcore.Blueprints.Core.Features.EntityDefinitions.UpdateReference;
using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace Dilcore.Blueprints.Core.Tests.Features.EntityDefinitions.Behaviors;

public class ModelLockRegistrationTests
{
    [TestCase(typeof(CreateEntityDefinitionCommand), typeof(Result<EntityDefinition>))]
    [TestCase(typeof(UpdateEntityDefinitionCommand), typeof(Result<EntityDefinition>))]
    [TestCase(typeof(AddEntityReferenceCommand), typeof(Result<EntityDefinition>))]
    [TestCase(typeof(UpdateEntityReferenceCommand), typeof(Result<EntityDefinition>))]
    [TestCase(typeof(RemoveEntityReferenceCommand), typeof(Result))]
    [TestCase(typeof(DeleteEntityDefinitionCommand), typeof(Result))]
    public void AddBlueprintsApplication_ModelChange_ShouldHoldTheModelLock(Type command, Type response)
    {
        // Arrange
        var behavior = typeof(IPipelineBehavior<,>).MakeGenericType(command, response);
        var locked = typeof(SerializeModelChangesBehavior<,>).MakeGenericType(command, response);

        // Act
        var services = new ServiceCollection().AddBlueprintsApplication();

        // Assert
        services.Where(service => service.ServiceType == behavior).Select(ImplementationOf).ShouldContain(locked);
    }

    private static Type? ImplementationOf(ServiceDescriptor service) => service.ImplementationType;
}