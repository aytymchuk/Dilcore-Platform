using Dilcore.Blueprints.Core.Abstractions;
using Dilcore.Blueprints.Core.Features.EntityDefinitions.GetTags;

namespace Dilcore.Blueprints.Core.Tests.Features.EntityDefinitions.GetTags;

[TestFixture]
public class GetEntityTagsHandlerTests
{
    [Test]
    public async Task Handle_RepeatedTags_ShouldListEachOnceIgnoringCase()
    {
        // Arrange
        var sut = CreateHandler(Result.Ok<IReadOnlyList<string>>(["stock", "sales", "Sales", "stock"]));

        // Act
        var tags = await sut.Handle(new GetEntityTagsQuery(), CancellationToken.None);

        // Assert
        tags.Value.ShouldBe(["Sales", "stock"]);
    }

    [Test]
    public async Task Handle_WhenRepositoryFails_ShouldPropagateFailure()
    {
        // Arrange
        var sut = CreateHandler(Result.Fail<IReadOnlyList<string>>("unavailable"));

        // Act
        var tags = await sut.Handle(new GetEntityTagsQuery(), CancellationToken.None);

        // Assert
        tags.IsFailed.ShouldBeTrue();
    }

    private static GetEntityTagsHandler CreateHandler(Result<IReadOnlyList<string>> stored)
    {
        var repository = new Mock<IEntityDefinitionRepository>();
        repository.Setup(x => x.GetTagsAsync(It.IsAny<CancellationToken>())).ReturnsAsync(stored);

        return new GetEntityTagsHandler(repository.Object);
    }
}