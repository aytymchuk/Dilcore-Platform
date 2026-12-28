using Dilcore.Authentication.Abstractions;
using Dilcore.Authentication.Http.Extensions;
using Dilcore.MultiTenant.Abstractions;
using Dilcore.MultiTenant.Abstractions.Exceptions;
using Dilcore.MultiTenant.Http.Extensions.Telemetry;
using Dilcore.Telemetry.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Moq;
using OpenTelemetry.Logs;
using Shouldly;

namespace Dilcore.Telemetry.Extensions.OpenTelemetry.Tests;

[TestFixture]
public class UnifiedLogRecordProcessorTests
{
    [Test]
    public void UnifiedLogRecordProcessor_ShouldEnrichLogs_WhenContextIsPresent()
    {
        // Act
        var tenantContext = new TenantContext(Guid.CreateVersion7(), "test-tenant", "test-shard");
        var userContext = new UserContext("test-user", "test@test.com", "Test User", [], [], []);
        var unifiedProcessor = CreateLogProcessor(tenantContext, userContext);
        var logRecord = CreateLogRecord();
        unifiedProcessor.OnEnd(logRecord);

        // Assert
        AssertEnrichedAttributes(logRecord);
    }

    [Test]
    public void UnifiedLogRecordProcessor_ShouldHandleMissingContext()
    {
        // Act
        var unifiedProcessor = CreateLogProcessor(null, null);
        var logRecord = CreateLogRecord();
        unifiedProcessor.OnEnd(logRecord);

        // Assert
        logRecord.Attributes!.ShouldNotContain(kv => kv.Key == TenantConstants.TelemetryTagName);
        logRecord.Attributes!.ShouldNotContain(kv => kv.Key == "user.id");
    }

    private static UnifiedLogRecordProcessor CreateLogProcessor(ITenantContext? tenantContext, IUserContext? userContext)
    {
        var tenantProvider = new TenantAttributeProvider(CreateTenantResolver(tenantContext).Object);
        var userProvider = new UserAttributeProvider(CreateUserResolver(userContext).Object);
        var attributeProviders = CreateAttributeProviders(tenantProvider, userProvider);
        return new UnifiedLogRecordProcessor(attributeProviders, Mock.Of<ILogger<UnifiedLogRecordProcessor>>());
    }

    private static Mock<ITenantContextResolver> CreateTenantResolver(ITenantContext? tenantContext)
    {
        var tenantResolverMock = new Mock<ITenantContextResolver>();
        if (tenantContext is null)
        {
            SetupMissingTenant(tenantResolverMock);
            return tenantResolverMock;
        }

        SetupPresentTenant(tenantResolverMock, tenantContext);
        return tenantResolverMock;
    }

    private static void SetupPresentTenant(Mock<ITenantContextResolver> tenantResolverMock, ITenantContext tenantContext)
    {
        tenantResolverMock.Setup(x => x.Resolve()).Returns(tenantContext);
        ITenantContext? outContext = tenantContext;
        tenantResolverMock.Setup(x => x.TryResolve(out outContext)).Returns(true);
    }

    private static void SetupMissingTenant(Mock<ITenantContextResolver> tenantResolverMock)
    {
        tenantResolverMock.Setup(x => x.Resolve()).Throws<TenantNotResolvedException>();
        ITenantContext? outContext = null;
        tenantResolverMock.Setup(x => x.TryResolve(out outContext)).Returns(false);
    }

    private static Mock<IUserContextResolver> CreateUserResolver(IUserContext? userContext)
    {
        var userResolverMock = new Mock<IUserContextResolver>();
        if (userContext is null)
        {
            SetupMissingUser(userResolverMock);
            return userResolverMock;
        }

        SetupPresentUser(userResolverMock, userContext);
        return userResolverMock;
    }

    private static void SetupPresentUser(Mock<IUserContextResolver> userResolverMock, IUserContext userContext)
    {
        IUserContext? outUserContext = userContext;
        userResolverMock.Setup(x => x.TryResolve(out outUserContext)).Returns(true);
    }

    private static void SetupMissingUser(Mock<IUserContextResolver> userResolverMock)
    {
        IUserContext? outUserContext = null;
        userResolverMock.Setup(x => x.TryResolve(out outUserContext)).Returns(false);
    }

    private static IEnumerable<ITelemetryAttributeProvider> CreateAttributeProviders(
        TenantAttributeProvider tenantProvider,
        UserAttributeProvider userProvider)
    {
        var serviceCollection = new ServiceCollection();
        serviceCollection.AddSingleton<ITelemetryAttributeProvider>(tenantProvider);
        serviceCollection.AddSingleton<ITelemetryAttributeProvider>(userProvider);
        return serviceCollection.BuildServiceProvider().GetServices<ITelemetryAttributeProvider>();
    }

    private static Dictionary<string, object?> IndexAttributes(IEnumerable<KeyValuePair<string, object?>> attributes)
    {
        var indexed = new Dictionary<string, object?>();
        foreach (var attribute in attributes)
        {
            indexed.Add(attribute.Key, attribute.Value);
        }

        return indexed;
    }

    private static void AssertEnrichedAttributes(LogRecord logRecord)
    {
        var attributes = IndexAttributes(logRecord.Attributes!);

        attributes.ShouldContainKey(TenantConstants.TelemetryTagName);
        attributes[TenantConstants.TelemetryTagName].ShouldBe("test-tenant");
        attributes.ShouldContainKey("user.id");
        attributes["user.id"].ShouldBe("test-user");
    }

    private static LogRecord CreateLogRecord()
    {
        try
        {
            // LogRecord has no public constructor, so we must use reflection to instantiate it for testing.
            // This depends on OpenTelemetry's internal implementation and may break if the type changes.
            var logRecord = (LogRecord)Activator.CreateInstance(typeof(LogRecord), nonPublic: true)!;
            logRecord.Attributes = [];
            return logRecord;
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException(
                "Failed to create LogRecord instance via reflection. " +
                "This likely means OpenTelemetry's LogRecord internal structure has changed. " +
                $"Exception: {ex.GetType().Name}: {ex.Message}", ex);
        }
    }
}