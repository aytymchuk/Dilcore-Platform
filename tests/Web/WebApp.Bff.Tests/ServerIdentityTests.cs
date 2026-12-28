using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Dilcore.WebApp.Bff.Tests;

[TestFixture]
public class ServerIdentityTests
{
    [Test]
    public async Task Kestrel_InTheBff_DoesNotNameItself()
    {
        // Arrange
        await using var factory = new BffFactory(TestEnvironments.Testing);

        // Act
        var options = factory.Services.GetRequiredService<IOptions<KestrelServerOptions>>();

        // Assert
        options.Value.AddServerHeader.ShouldBeFalse();
    }
}