using Dilcore.Blueprints.Core.Features.EntityDefinitions.Behaviors;
using Dilcore.Blueprints.Core.Features.EntityDefinitions.Update;
using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace Dilcore.Blueprints.Core.Tests.Features.EntityDefinitions.Behaviors;

public class ModelLockRegistrationTests
{
    [Test]
    public void AddBlueprintsApplication_Update_ShouldHoldTheModelLock()
    {
        // Arrange & Act
        var services = new ServiceCollection().AddBlueprintsApplication();

        // Assert
        var locked = typeof(SerializeModelChangesBehavior<UpdateEntityDefinitionCommand, Result<EntityDefinition>>);
        services.Select(ImplementationOf).ShouldContain(locked);
    }

    private static Type? ImplementationOf(ServiceDescriptor service) => service.ImplementationType;
}