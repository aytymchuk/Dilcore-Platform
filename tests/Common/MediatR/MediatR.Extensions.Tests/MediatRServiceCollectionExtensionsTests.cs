using System.Diagnostics;
using FluentResults;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Moq;
using Shouldly;

namespace Dilcore.MediatR.Extensions.Tests;

public class MediatRServiceCollectionExtensionsTests
{
    private ServiceProvider _serviceProvider;
    private ListLogger _listLogger = null!;

    [SetUp]
    public void Setup()
    {
        var services = new ServiceCollection();
        _listLogger = new ListLogger();
        services.AddSingleton(_listLogger);
        services.AddLogging(ConfigureLogging);

        var hostEnvironment = new Mock<IHostEnvironment>();
        hostEnvironment.Setup(x => x.EnvironmentName).Returns(Environments.Development);
        services.AddSingleton(hostEnvironment.Object);

        services.AddMediatRInfrastructure(typeof(MediatRServiceCollectionExtensionsTests).Assembly);
        _serviceProvider = services.BuildServiceProvider();
    }

    [TearDown]
    public void TearDown()
    {
        _serviceProvider.Dispose();
    }

    [Test]
    public async Task AddMediatRInfrastructure_ShouldRegisterHandlersAndBehaviors()
    {
        // Arrange
        var mediator = _serviceProvider.GetRequiredService<IMediator>();

        // Act
        var response = await mediator.Send(new ServiceCollectionTestCommand { Input = "Test" });

        // Assert
        response.IsSuccess.ShouldBeTrue();
        response.Value.ShouldBe("Processed: Test");
    }

    [Test]
    public async Task LoggingBehavior_ShouldLogRequestHandling()
    {
        // Arrange
        var mediator = _serviceProvider.GetRequiredService<IMediator>();
        var listLogger = _serviceProvider.GetRequiredService<ListLogger>();
        listLogger.Clear();

        // Act
        await mediator.Send(new ServiceCollectionTestCommand { Input = "Test" });

        // Assert
        listLogger.Logs.ShouldContain(l => l.Contains("Handling ServiceCollectionTestCommand"));
        listLogger.Logs.ShouldContain(l => l.Contains("Handled ServiceCollectionTestCommand"));
    }

    [Test]
    public async Task LoggingBehavior_ShouldLogFailure_OnResultFailed()
    {
        // Arrange
        var mediator = _serviceProvider.GetRequiredService<IMediator>();
        var listLogger = _serviceProvider.GetRequiredService<ListLogger>();
        listLogger.Clear();

        // Act
        await mediator.Send(new ServiceCollectionTestCommand { Input = "FailRequest" });

        // Assert
        listLogger.Logs.ShouldContain(l => l.Contains("Handled ServiceCollectionTestCommand with errors: Simulated Error"));
    }

    [Test]
    public async Task TracingBehavior_ShouldCreateActivity()
    {
        // Arrange
        var activities = new List<Activity>();
        using var listener = CreateActivityListener(activities);
        ActivitySource.AddActivityListener(listener);
        var mediator = _serviceProvider.GetRequiredService<IMediator>();

        // Act
        await mediator.Send(new ServiceCollectionTestCommand { Input = "Test" });

        // Assert
        activities.ShouldNotBeEmpty();
        AssertCommandActivity(activities.Single());
    }

    private void ConfigureLogging(ILoggingBuilder builder)
    {
        builder.AddProvider(new ListLoggerProvider(_listLogger));
    }

    private static ActivityListener CreateActivityListener(List<Activity> activities)
    {
        return new ActivityListener
        {
            ShouldListenTo = s => s.Name == "Application.Operations",
            Sample = SampleAllData,
            ActivityStarted = activities.Add
        };
    }

    private static ActivitySamplingResult SampleAllData(ref ActivityCreationOptions<ActivityContext> options)
    {
        return ActivitySamplingResult.AllData;
    }

    private static void AssertCommandActivity(Activity activity)
    {
        activity.OperationName.ShouldBe("Command: ServiceCollectionTestCommand");
        activity.GetTagItem("mediatr.request_name").ShouldBe("ServiceCollectionTestCommand");
    }
}