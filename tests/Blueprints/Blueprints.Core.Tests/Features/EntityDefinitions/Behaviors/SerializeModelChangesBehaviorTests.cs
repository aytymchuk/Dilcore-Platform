using Dilcore.Blueprints.Core.Abstractions;
using Dilcore.Blueprints.Core.Features.EntityDefinitions.AddReference;
using Dilcore.Blueprints.Core.Features.EntityDefinitions.Behaviors;
using Dilcore.Blueprints.Core.Features.EntityDefinitions.Create;
using Dilcore.Blueprints.Core.Features.EntityDefinitions.Delete;
using Dilcore.Blueprints.Core.Features.EntityDefinitions.RemoveReference;
using Dilcore.Blueprints.Core.Features.EntityDefinitions.Update;
using Dilcore.Blueprints.Core.Features.EntityDefinitions.UpdateReference;
using Microsoft.Extensions.Logging.Abstractions;

namespace Dilcore.Blueprints.Core.Tests.Features.EntityDefinitions.Behaviors;

[TestFixture]
public class SerializeModelChangesBehaviorTests
{
    private const int Attempts = 3;

    private Mock<IEntityModelLockGrain> _lock = null!;
    private SerializeModelChangesBehavior<DeleteEntityDefinitionCommand, Result> _sut = null!;
    private int _runs;

    [SetUp]
    public void SetUp()
    {
        _runs = 0;
        _lock = new Mock<IEntityModelLockGrain>();
        var fixture = new EntityDefinitionGrainAccessorFixture();
        fixture.SetupModelLock(_lock.Object);
        var timing = new ModelLockWait(Attempts, TimeSpan.Zero, TimeSpan.FromMilliseconds(5));
        _sut = new(fixture.Accessor, timing, NullLogger<SerializeModelChangesBehavior<DeleteEntityDefinitionCommand, Result>>.Instance);
    }

    [Test]
    public async Task Handle_WhenTheLockComesFree_ShouldRunAndRelease()
    {
        // Arrange
        _lock.SetupSequence(x => x.TryAcquireAsync(It.IsAny<Guid>())).ReturnsAsync(false).ReturnsAsync(true);

        // Act
        var result = await SendAsync(SucceedAsync);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        _runs.ShouldBe(1);
        _lock.Verify(x => x.ReleaseAsync(It.IsAny<Guid>()), Times.Once);
    }

    [Test]
    public async Task Handle_WhenTheLockStaysTaken_ShouldReturnAConflictAndNotRun()
    {
        // Arrange
        _lock.Setup(x => x.TryAcquireAsync(It.IsAny<Guid>())).ReturnsAsync(false);

        // Act
        var result = await SendAsync(SucceedAsync);

        // Assert
        result.Errors.ShouldHaveSingleItem().ShouldBeOfType<ConflictError>()
            .Code.ShouldBe(ProblemDetailsConstants.ModelBusy);
        _runs.ShouldBe(0);
        _lock.Verify(x => x.TryAcquireAsync(It.IsAny<Guid>()), Times.Exactly(Attempts + 1));
    }

    [Test]
    public async Task Handle_WhenTheCommandThrows_ShouldRelease()
    {
        // Arrange
        _lock.Setup(x => x.TryAcquireAsync(It.IsAny<Guid>())).ReturnsAsync(true);

        // Act
        await Should.ThrowAsync<InvalidOperationException>(SendThrowingAsync);

        // Assert
        _lock.Verify(x => x.ReleaseAsync(It.IsAny<Guid>()), Times.Once);
    }

    [Test]
    public async Task Handle_WhileTheCommandRuns_ShouldKeepRenewingTheLock()
    {
        // Arrange
        var renewedTwice = SetupRenewalsAsync(Task.CompletedTask);

        // Act
        var result = await SendAsync(SucceedAfterRenewalsAsync);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        _lock.Verify(x => x.ReleaseAsync(It.IsAny<Guid>()), Times.Once);

        Task<Result> SucceedAfterRenewalsAsync() => SucceedAfterAsync(renewedTwice);
    }

    [Test]
    public async Task Handle_WhenARenewalFails_ShouldKeepTryingAndReturnTheResult()
    {
        // Arrange
        var renewedTwice = SetupRenewalsAsync(Task.FromException(new TimeoutException()));

        // Act
        var result = await SendAsync(SucceedAfterRenewalsAsync);

        // Assert
        result.IsSuccess.ShouldBeTrue();

        Task<Result> SucceedAfterRenewalsAsync() => SucceedAfterAsync(renewedTwice);
    }

    [TestCase(typeof(CreateEntityDefinitionCommand))]
    [TestCase(typeof(UpdateEntityDefinitionCommand))]
    [TestCase(typeof(DeleteEntityDefinitionCommand))]
    [TestCase(typeof(AddEntityReferenceCommand))]
    [TestCase(typeof(UpdateEntityReferenceCommand))]
    [TestCase(typeof(RemoveEntityReferenceCommand))]
    public void Command_ThatChangesTheModel_ShouldBeMarkedAsAModelChange(Type command)
    {
        // Arrange & Act & Assert
        typeof(IEntityModelChange).IsAssignableFrom(command).ShouldBeTrue();
    }

    private Task<Result> SendAsync(Func<Task<Result>> handler)
    {
        return _sut.Handle(new DeleteEntityDefinitionCommand(Guid.CreateVersion7()), Next, CancellationToken.None);

        Task<Result> Next(CancellationToken token) => handler();
    }

    private Task<Result> SucceedAsync()
    {
        _runs++;
        return Task.FromResult(Result.Ok());
    }

    private Task<Result> SendThrowingAsync() => SendAsync(ThrowAsync);

    private Task SetupRenewalsAsync(Task answer)
    {
        var renewedTwice = new TaskCompletionSource();
        var renewals = 0;
        _lock.Setup(x => x.TryAcquireAsync(It.IsAny<Guid>())).ReturnsAsync(true);
        _lock.Setup(x => x.RenewAsync(It.IsAny<Guid>())).Callback(Count).Returns(answer);
        return renewedTwice.Task;

        void Count()
        {
            if (++renewals == 2)
            {
                renewedTwice.SetResult();
            }
        }
    }

    private static async Task<Result> SucceedAfterAsync(Task renewed)
    {
        await renewed.WaitAsync(TimeSpan.FromSeconds(5));
        return Result.Ok();
    }

    private static Task<Result> ThrowAsync() => throw new InvalidOperationException("Storage failed.");
}