using Shouldly;

namespace Dilcore.Blueprints.Actors.Tests;

[TestFixture]
public class ModelLeaseTests
{
    private ManualTimeProvider _time = null!;
    private ModelLease _sut = null!;

    [SetUp]
    public void SetUp()
    {
        _time = new ManualTimeProvider();
        _sut = new ModelLease(_time);
    }

    [Test]
    public void TryAcquire_WhileHeld_ShouldRefuseAnotherHolder()
    {
        // Arrange
        _sut.TryAcquire(Guid.CreateVersion7()).ShouldBeTrue();

        // Act
        var result = _sut.TryAcquire(Guid.CreateVersion7());

        // Assert
        result.ShouldBeFalse();
    }

    [Test]
    public void Release_ByTheHolder_ShouldLetAnotherAcquire()
    {
        // Arrange
        var holder = Guid.CreateVersion7();
        _sut.TryAcquire(holder);

        // Act
        _sut.Release(holder);

        // Assert
        _sut.TryAcquire(Guid.CreateVersion7()).ShouldBeTrue();
    }

    [Test]
    public void Release_BySomeoneElse_ShouldKeepTheLock()
    {
        // Arrange
        _sut.TryAcquire(Guid.CreateVersion7());

        // Act
        _sut.Release(Guid.CreateVersion7());

        // Assert
        _sut.TryAcquire(Guid.CreateVersion7()).ShouldBeFalse();
    }

    [Test]
    public void Renew_ByTheHolder_ShouldKeepTheLockPastTheFirstExpiry()
    {
        // Arrange
        var holder = Guid.CreateVersion7();
        _sut.TryAcquire(holder);
        _time.Advance(ModelLease.Duration / 2);

        // Act
        _sut.Renew(holder);
        _time.Advance(ModelLease.Duration / 2);

        // Assert
        _sut.TryAcquire(Guid.CreateVersion7()).ShouldBeFalse();
    }

    [Test]
    public void Renew_AfterAnotherTookTheLock_ShouldNotTakeItBack()
    {
        // Arrange
        var late = Guid.CreateVersion7();
        var next = Guid.CreateVersion7();
        _sut.TryAcquire(late);
        _time.Advance(ModelLease.Duration);
        _sut.TryAcquire(next);

        // Act
        _sut.Renew(late);
        _sut.Release(next);

        // Assert
        _sut.TryAcquire(Guid.CreateVersion7()).ShouldBeTrue();
    }

    [Test]
    public void TryAcquire_AfterTheLeaseRanOut_ShouldSucceed()
    {
        // Arrange
        _sut.TryAcquire(Guid.CreateVersion7());
        _time.Advance(ModelLease.Duration);

        // Act
        var result = _sut.TryAcquire(Guid.CreateVersion7());

        // Assert
        result.ShouldBeTrue();
    }
}