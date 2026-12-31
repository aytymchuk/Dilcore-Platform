using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace Dilcore.Data.WebApi.Tests;

[TestFixture]
public class DataModuleRegistrationTests
{
    [Test]
    public void AddDataModule_RegistersCoreAndStoreServices()
    {
        // Arrange
        var builder = WebApplication.CreateBuilder();

        // Act
        var returned = builder.AddDataModule();

        // Assert
        returned.ShouldBe(builder);
        builder.Services.Any(IsMediatorService).ShouldBeTrue();
    }

    private static bool IsMediatorService(ServiceDescriptor descriptor) =>
        descriptor.ServiceType == typeof(IMediator);
}