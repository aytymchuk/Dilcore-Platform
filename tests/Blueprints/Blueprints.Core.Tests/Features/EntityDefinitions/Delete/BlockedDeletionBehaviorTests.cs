using Dilcore.Blueprints.Core.Abstractions;
using Dilcore.Blueprints.Core.Features.EntityDefinitions.Delete;
using Dilcore.Blueprints.Core.Features.EntityDefinitions.Delete.Behaviors;

namespace Dilcore.Blueprints.Core.Tests.Features.EntityDefinitions.Delete;

public class BlockedDeletionBehaviorTests
{
    private readonly EntityDefinition _entity = new() { Id = Guid.CreateVersion7(), DisplayName = "Order" };
    private Mock<IEntityDefinitionRepository> _repository = null!;
    private Mock<IEntityDependencySource> _source = null!;
    private BlockedDeletionBehavior _sut = null!;
    private int _deletions;

    [SetUp]
    public void Setup()
    {
        _repository = new Mock<IEntityDefinitionRepository>();
        _source = new Mock<IEntityDependencySource>();
        _sut = new BlockedDeletionBehavior(_repository.Object, [_source.Object]);
        _deletions = 0;
        SetupEntity(_entity);
    }

    [Test]
    public async Task Handle_WhenNothingDependsOnTheEntity_ShouldDelete()
    {
        // Arrange
        SetupBlockers(0);

        // Act
        var result = await HandleAsync();

        // Assert
        result.IsSuccess.ShouldBeTrue();
        _deletions.ShouldBe(1);
    }

    [Test]
    public async Task Handle_WhenManyThingsDependOnTheEntity_ShouldListTenWithTheTotal()
    {
        // Arrange
        SetupBlockers(11);

        // Act
        var result = await HandleAsync();

        // Assert
        var error = result.Errors.ShouldHaveSingleItem().ShouldBeOfType<BlockedError>();
        error.Total.ShouldBe(11);
        error.Items.Count.ShouldBe(10);
        _deletions.ShouldBe(0);
    }

    [Test]
    public async Task Handle_WhenTheEntityIsMissing_ShouldLeaveItToTheHandler()
    {
        // Arrange
        SetupEntity(null);

        // Act
        await HandleAsync();

        // Assert
        _deletions.ShouldBe(1);
    }

    [Test]
    public async Task Handle_WhenTheReadFails_ShouldNotDelete()
    {
        // Arrange
        _repository
            .Setup(x => x.GetByIdAsync(_entity.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Fail<EntityDefinition?>("unavailable"));

        // Act
        var result = await HandleAsync();

        // Assert
        result.IsFailed.ShouldBeTrue();
        _deletions.ShouldBe(0);
    }

    [Test]
    public async Task Handle_WhenASourceFails_ShouldNotDelete()
    {
        // Arrange
        SetupSource(Result.Fail<IReadOnlyList<Blocker>>("unavailable"));

        // Act
        var result = await HandleAsync();

        // Assert
        result.Errors.ShouldHaveSingleItem().Message.ShouldBe("unavailable");
        _deletions.ShouldBe(0);
    }

    private Task<Result> HandleAsync() =>
        _sut.Handle(new DeleteEntityDefinitionCommand(_entity.Id), DeleteAsync, CancellationToken.None);

    private Task<Result> DeleteAsync(CancellationToken cancellationToken)
    {
        _deletions++;
        return Task.FromResult(Result.Ok());
    }

    private void SetupEntity(EntityDefinition? entity) =>
        _repository
            .Setup(x => x.GetByIdAsync(_entity.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Ok(entity));

    private void SetupBlockers(int count) =>
        SetupSource(Result.Ok<IReadOnlyList<Blocker>>(Enumerable.Range(0, count).Select(ToBlocker).ToList()));

    private void SetupSource(Result<IReadOnlyList<Blocker>> answer) =>
        _source
            .Setup(x => x.FindAsync(_entity, It.IsAny<CancellationToken>()))
            .ReturnsAsync(answer);

    private static Blocker ToBlocker(int number) => new(Guid.CreateVersion7(), $"Item {number}", "basedOn");
}