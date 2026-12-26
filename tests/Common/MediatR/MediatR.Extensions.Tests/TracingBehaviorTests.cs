using System.Diagnostics;
using FluentResults;
using Microsoft.Extensions.Hosting;
using Moq;
using Shouldly;

namespace Dilcore.MediatR.Extensions.Tests;

[TestFixture]
public class TracingBehaviorTests
{
    private Mock<IHostEnvironment> _environmentMock;
    private List<Activity> _activities;
    private ActivityListener _activityListener;

    [SetUp]
    public void SetUp()
    {
        _environmentMock = new Mock<IHostEnvironment>();
        _environmentMock.Setup(x => x.EnvironmentName).Returns("Development");

        _activities = new List<Activity>();


        _activityListener = new ActivityListener
        {
            ShouldListenTo = _ => true,
            Sample = SampleAllData,
            ActivityStarted = RecordActivity
        };

        ActivitySource.AddActivityListener(_activityListener);
    }

    [TearDown]
    public void TearDown()
    {
        _activityListener.Dispose();

        _activities.Clear();
    }

    [Test]
    public async Task Handle_ShouldCreateCommandActivity_WhenRequestIsCommand()
    {
        // Arrange
        var behavior = new TracingBehavior<TestCommand, Result>(_environmentMock.Object);
        var request = new TestCommand();

        // Act
        await behavior.Handle(request, ReturnOkResultAsync, CancellationToken.None);

        // Assert
        var activity = _activities.Single();
        activity.DisplayName.ShouldBe("Command: TestCommand");
        activity.Kind.ShouldBe(ActivityKind.Internal);
        activity.GetTagItem("db.system").ShouldBeNull();
    }

    [Test]
    public async Task Handle_ShouldCreateQueryActivity_WithJsonPayload_WhenRequestIsQuery()
    {
        // Arrange
        var behavior = new TracingBehavior<TestQuery, Result<string>>(_environmentMock.Object);
        var request = new TestQuery { Id = 123, SearchTerm = "test" };

        // Act
        await behavior.Handle(request, ReturnSuccessResultAsync, CancellationToken.None);

        // Assert
        AssertQueryActivity(_activities.Single());
    }

    private static void AssertQueryActivity(Activity activity)
    {
        activity.DisplayName.ShouldBe("Query: TestQuery");
        activity.Kind.ShouldBe(ActivityKind.Client);
        activity.GetTagItem("db.system").ShouldBe("mediatr");
        var json = activity.GetTagItem("db.statement") as string;
        json.ShouldNotBeNull();
        json.ShouldContain("\"Id\":123");
        json.ShouldContain("\"SearchTerm\":\"test\"");
    }

    [Test]
    public async Task Handle_ShouldNotLogPayload_WhenEnvironmentIsProduction()
    {
        // Arrange
        _environmentMock.Setup(x => x.EnvironmentName).Returns(Environments.Production);
        var behavior = new TracingBehavior<TestQuery, Result<string>>(_environmentMock.Object);
        var request = new TestQuery { Id = 123, SearchTerm = "test" };

        // Act
        await behavior.Handle(request, ReturnSuccessResultAsync, CancellationToken.None);

        // Assert
        var activity = _activities.Single();
        activity.GetTagItem("db.statement").ShouldBeNull();
    }

    [Test]
    public async Task Handle_ShouldCreateGenericActivity_WhenRequestIsGeneralRequest()
    {
        // Arrange
        var behavior = new TracingBehavior<TestRequest, Unit>(_environmentMock.Object);
        var request = new TestRequest();

        // Act
        await behavior.Handle(request, ReturnUnitAsync, CancellationToken.None);

        // Assert
        var activity = _activities.Single();
        activity.DisplayName.ShouldBe("MediatR: TestRequest");
        activity.Kind.ShouldBe(ActivityKind.Internal);
    }

    private static ActivitySamplingResult SampleAllData(ref ActivityCreationOptions<ActivityContext> options)
    {
        return ActivitySamplingResult.AllData;
    }

    private void RecordActivity(Activity activity)
    {
        _activities.Add(activity);
    }

    private static Task<Result> ReturnOkResultAsync(CancellationToken cancellationToken)
    {
        return Task.FromResult(Result.Ok());
    }

    private static Task<Result<string>> ReturnSuccessResultAsync(CancellationToken cancellationToken)
    {
        return Task.FromResult(Result.Ok("success"));
    }

    private static Task<Unit> ReturnUnitAsync(CancellationToken cancellationToken)
    {
        return Task.FromResult(Unit.Value);
    }
}