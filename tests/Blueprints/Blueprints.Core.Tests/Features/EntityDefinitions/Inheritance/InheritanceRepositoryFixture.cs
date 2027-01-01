using Dilcore.Blueprints.Core.Abstractions;
using Dilcore.Blueprints.Core.Features.EntityDefinitions.Inheritance;
using Dilcore.Blueprints.Domain.Entities.Fields;

namespace Dilcore.Blueprints.Core.Tests.Features.EntityDefinitions.Inheritance;

/// <summary>A repository over definitions kept in memory.</summary>
internal sealed class InheritanceRepositoryFixture
{
    private readonly Dictionary<Guid, EntityDefinition> _stored = [];

    public InheritanceRepositoryFixture()
    {
        Repository
            .Setup(x => x.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .Returns<Guid, CancellationToken>(FindAsync);
        Repository
            .Setup(x => x.GetBySchemaNameAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns<string, CancellationToken>(FindBySchemaNameAsync);
        Repository
            .Setup(x => x.GetByIdsAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
            .Returns<IReadOnlyCollection<Guid>, CancellationToken>(FindManyAsync);
        Repository
            .Setup(x => x.GetByExtendsEntityIdsAsync(
                It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
            .Returns<IReadOnlyCollection<Guid>, CancellationToken>(FindDerivedOfAnyAsync);
        Reader = new InheritanceReader(Repository.Object);
        TakenNames = new TakenFieldNamesReader(Reader);
        ReferenceChains = new ReferenceChainReader(Repository.Object, Reader);
    }

    public Mock<IEntityDefinitionRepository> Repository { get; } = new();

    public InheritanceReader Reader { get; }

    public TakenFieldNamesReader TakenNames { get; }

    public ReferenceChainReader ReferenceChains { get; }

    public EntityDefinition Store(
        string displayName, Guid? baseId = null, string? field = null, params EntityReference[] references)
    {
        var fields = field is null ? [] : new[] { Field(field) };
        var entity = new EntityDefinition(fields, references)
        {
            Id = Guid.CreateVersion7(),
            DisplayName = displayName,
            ExtendsEntityId = baseId
        };
        _stored[entity.Id] = entity;
        return entity;
    }

    public void Replace(EntityDefinition entity) => _stored[entity.Id] = entity;

    public void FailReadOf(Guid id) =>
        Repository
            .Setup(x => x.GetByIdAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Fail<EntityDefinition?>("unavailable"));

    public void FailDerivedReads() =>
        Repository
            .Setup(x => x.GetByExtendsEntityIdsAsync(
                It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Fail<IReadOnlyList<EntityDefinition>>("unavailable"));

    public void FailReadsOfMany() =>
        Repository
            .Setup(x => x.GetByIdsAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Fail<IReadOnlyList<EntityDefinition>>("unavailable"));

    private static FieldDefinition Field(string schemaName) =>
        new() { SchemaName = schemaName, DisplayName = schemaName, Type = FieldType.String };

    private Task<Result<EntityDefinition?>> FindAsync(Guid id, CancellationToken token) =>
        Task.FromResult(Result.Ok<EntityDefinition?>(_stored.GetValueOrDefault(id)));

    private Task<Result<EntityDefinition?>> FindBySchemaNameAsync(string schemaName, CancellationToken token)
    {
        var found = _stored.Values.FirstOrDefault(
            x => x.SchemaName.Equals(schemaName, StringComparison.OrdinalIgnoreCase));
        return Task.FromResult(Result.Ok(found));
    }

    private Task<Result<IReadOnlyList<EntityDefinition>>> FindDerivedOfAnyAsync(
        IReadOnlyCollection<Guid> baseIds, CancellationToken token)
    {
        var derived = _stored.Values.Where(x => x.ExtendsEntityId is { } id && baseIds.Contains(id)).ToList();
        return Task.FromResult(Result.Ok<IReadOnlyList<EntityDefinition>>(derived));
    }

    private Task<Result<IReadOnlyList<EntityDefinition>>> FindManyAsync(
        IReadOnlyCollection<Guid> ids, CancellationToken token)
    {
        var found = _stored.Values.Where(x => ids.Contains(x.Id)).ToList();
        return Task.FromResult(Result.Ok<IReadOnlyList<EntityDefinition>>(found));
    }
}