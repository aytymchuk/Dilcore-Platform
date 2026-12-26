using Shouldly;

namespace Dilcore.MultiTenant.Abstractions.Tests;

[TestFixture]
public class TenantGrainKeyTests
{
    [Test]
    public void Format_ShouldReturnTenantId_WhenTenantIdIsPresent()
    {
        // Arrange
        var tenantId = Guid.CreateVersion7();

        // Act
        var keyExtension = TenantGrainKey.Format(tenantId);

        // Assert
        keyExtension.ShouldBe(tenantId.ToString("D"));
    }

    [Test]
    public void Format_ShouldThrow_WhenTenantIdIsEmpty()
    {
        // Act & Assert
        Should.Throw<ArgumentException>(FormatEmptyTenantId);
    }

    [Test]
    public void ParseTenantId_ShouldReturnTenantId_WhenExtensionIsValid()
    {
        // Arrange
        var tenantId = Guid.CreateVersion7();

        // Act
        var parsed = TenantGrainKey.ParseTenantId(tenantId.ToString("D"));

        // Assert
        parsed.ShouldBe(tenantId);
    }

    [Test]
    public void ParseTenantId_ShouldThrow_WhenExtensionIsMissing()
    {
        // Act & Assert
        Should.Throw<InvalidOperationException>(ParseMissingTenantId);
    }

    private static void FormatEmptyTenantId()
    {
        TenantGrainKey.Format(Guid.Empty);
    }

    private static void ParseMissingTenantId()
    {
        TenantGrainKey.ParseTenantId(null);
    }
}