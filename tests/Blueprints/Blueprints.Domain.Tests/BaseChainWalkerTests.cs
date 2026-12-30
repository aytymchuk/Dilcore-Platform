using Dilcore.Blueprints.Domain.Entities;

namespace Dilcore.Blueprints.Domain.Tests;

[TestFixture]
public class BaseChainWalkerTests
{
    private readonly Dictionary<Guid, EntityDefinition> _stored = [];

    [SetUp]
    public void SetUp() => _stored.Clear();

    [Test]
    public async Task WalkAsync_WithoutABase_ShouldBeEmptyAndComplete()
    {
        // Act
        var chain = await WalkAsync(Guid.CreateVersion7(), null);

        // Assert
        chain.Bases.ShouldBeEmpty();
        chain.IsIncomplete.ShouldBeFalse();
    }

    [Test]
    public async Task WalkAsync_SeveralLevels_ShouldListTheNearestFirst()
    {
        // Arrange
        var party = Store("Party");
        var contact = Store("Contact", party.Id);

        // Act
        var chain = await WalkAsync(Guid.CreateVersion7(), contact.Id);

        // Assert
        chain.Bases.ShouldBe([contact, party]);
        chain.IsIncomplete.ShouldBeFalse();
    }

    [Test]
    public async Task WalkAsync_MissingBase_ShouldKeepTheFoundOnesAndBeIncomplete()
    {
        // Arrange
        var contact = Store("Contact", Guid.CreateVersion7());

        // Act
        var chain = await WalkAsync(Guid.CreateVersion7(), contact.Id);

        // Assert
        chain.Bases.ShouldBe([contact]);
        chain.IsIncomplete.ShouldBeTrue();
    }

    [Test]
    public async Task WalkAsync_Loop_ShouldStopAndBeIncomplete()
    {
        // Arrange
        var entityId = Guid.CreateVersion7();
        var contact = Store("Contact", entityId);

        // Act
        var chain = await WalkAsync(entityId, contact.Id);

        // Assert
        chain.Bases.ShouldBe([contact]);
        chain.IsIncomplete.ShouldBeTrue();
    }

    private EntityDefinition Store(string displayName, Guid? baseId = null)
    {
        var entity = new EntityDefinition
        {
            Id = Guid.CreateVersion7(),
            DisplayName = displayName,
            ExtendsEntityId = baseId
        };
        _stored[entity.Id] = entity;
        return entity;
    }

    private Task<BaseChain> WalkAsync(Guid entityId, Guid? baseId) =>
        BaseChainWalker.WalkAsync(entityId, baseId, FindAsync);

    private Task<EntityDefinition?> FindAsync(Guid id) => Task.FromResult(_stored.GetValueOrDefault(id));
}