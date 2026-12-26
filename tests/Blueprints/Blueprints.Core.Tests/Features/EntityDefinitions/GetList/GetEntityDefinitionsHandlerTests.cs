using Dilcore.Blueprints.Core.Abstractions;
using Dilcore.Blueprints.Core.Features.EntityDefinitions.GetList;

namespace Dilcore.Blueprints.Core.Tests.Features.EntityDefinitions.GetList;

public class GetEntityDefinitionsHandlerTests
{
    private Mock<IEntityDefinitionRepository> _repositoryMock = null!;
    private GetEntityDefinitionsHandler _sut = null!;

    [SetUp]
    public void Setup()
    {
        _repositoryMock = new Mock<IEntityDefinitionRepository>();
        _sut = new GetEntityDefinitionsHandler(_repositoryMock.Object);
    }

    [Test]
    public async Task Handle_WhenRepositorySucceeds_ShouldReturnPagedResult()
    {
        // Arrange
        SetupDefaultPagedResult();
        var query = new GetEntityDefinitionsQuery { Skip = 0, Take = 20 };

        // Act
        var result = await _sut.Handle(query, CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Items.Count.ShouldBe(1);
        result.Value.TotalCount.ShouldBe(1);
    }

    [Test]
    public async Task Handle_WhenRepositorySucceeds_ShouldPassThroughAllParameters()
    {
        // Arrange
        var tags = new List<string> { "crm" };
        var ct = CancellationToken.None;

        SetupPagedResult([], tags, ct);

        // Act
        var result = await _sut.Handle(CreatePassThroughQuery(tags), ct);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        VerifyPagedQuery(tags, ct);
    }

    [Test]
    public async Task Handle_WhenRepositoryFails_ShouldPropagateFailure()
    {
        // Arrange
        _repositoryMock
            .Setup(x => x.GetPagedAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<string?>(), It.IsAny<bool?>(), It.IsAny<IReadOnlyList<string>?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Fail<(IReadOnlyList<EntityDefinition>, long)>("Database error."));

        var query = new GetEntityDefinitionsQuery { Skip = 0, Take = 20 };

        // Act
        var result = await _sut.Handle(query, CancellationToken.None);

        // Assert
        result.IsFailed.ShouldBeTrue();
        result.Errors.ShouldHaveSingleItem().Message.ShouldBe("Database error.");
    }

    private void SetupDefaultPagedResult()
    {
        var items = new List<EntityDefinition>
        {
            new EntityDefinition(fields: null) { Id = Guid.CreateVersion7(), DisplayName = "Entity 1", SchemaName = "entity1" }
        };
        _repositoryMock
            .Setup(x => x.GetPagedAsync(0, 20, null, null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Ok<(IReadOnlyList<EntityDefinition>, long)>((items, 1L)));
    }

    private static GetEntityDefinitionsQuery CreatePassThroughQuery(List<string> tags)
    {
        return new GetEntityDefinitionsQuery
        {
            Skip = 10,
            Take = 5,
            SearchTerm = "search",
            IsAbstract = true,
            Tags = tags
        };
    }

    private void SetupPagedResult(List<EntityDefinition> items, List<string> tags, CancellationToken ct)
    {
        _repositoryMock
            .Setup(x => x.GetPagedAsync(10, 5, "search", true, It.Is<IReadOnlyList<string>?>(t => t != null && t.SequenceEqual(tags)), ct))
            .ReturnsAsync(Result.Ok<(IReadOnlyList<EntityDefinition>, long)>((items, 0)));
    }

    private void VerifyPagedQuery(List<string> tags, CancellationToken ct)
    {
        _repositoryMock.Verify(
            x => x.GetPagedAsync(10, 5, "search", true, It.Is<IReadOnlyList<string>?>(t => t != null && t.SequenceEqual(tags)), ct),
            Times.Once);
    }
}