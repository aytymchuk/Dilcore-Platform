using AutoMapper;
using Dilcore.Blueprints.Contracts.EntityDefinitions;
using Dilcore.Blueprints.Core.Abstractions;
using Dilcore.Blueprints.Core.Features.EntityDefinitions;
using Dilcore.Blueprints.Core.Features.EntityDefinitions.Behaviors;
using Dilcore.Blueprints.Core.Features.EntityDefinitions.GetById;
using Dilcore.Blueprints.Core.Features.EntityDefinitions.GetList;
using Dilcore.Blueprints.Core.Features.EntityDefinitions.UpdateReference;
using Dilcore.Blueprints.Core.Profiles;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Dilcore.Blueprints.Core.Tests.Features.EntityDefinitions.Behaviors;

[TestFixture]
public class DescribeRelationshipsBehaviorTests
{
    private Mock<IEntityDefinitionRepository> _repository = null!;
    private RelationshipDescriber _describer = null!;

    [SetUp]
    public void Setup()
    {
        _repository = new Mock<IEntityDefinitionRepository>();
        _describer = new RelationshipDescriber(_repository.Object);
    }

    [Test]
    public async Task Handle_WhenNextFails_ShouldNotReadRelatedEntities()
    {
        // Arrange
        var failure = Result.Fail<EntityDefinition>("failed");

        // Act
        var result = await SendQueryAsync(failure);

        // Assert
        result.ShouldBe(failure);
        _repository.VerifyNoOtherCalls();
    }

    [Test]
    public async Task Handle_QueryWhenDescribingFails_ShouldFail()
    {
        // Arrange
        SetupRelated(Result.Fail<IReadOnlyList<EntityDefinition>>("unavailable"));

        // Act
        var result = await SendQueryAsync(Result.Ok(Related("Order")));

        // Assert
        result.IsFailed.ShouldBeTrue();
    }

    [Test]
    public async Task Handle_CommandWhenDescribingFails_ShouldKeepTheSavedSuccess()
    {
        // Arrange
        var saved = Related("Order");
        SetupRelated(Result.Fail<IReadOnlyList<EntityDefinition>>("unavailable"));
        var sut = new DescribeRelationshipsBehavior<UpdateEntityReferenceCommand>(
            _describer, NullLogger<DescribeRelationshipsBehavior<UpdateEntityReferenceCommand>>.Instance);
        var command = new UpdateEntityReferenceCommand { Name = "Payer", ReverseName = "Bills" };

        // Act
        var result = await sut.Handle(command, Next, CancellationToken.None);

        // Assert
        result.Value.Id.ShouldBe(saved.Id);
        var sent = ToDto(result.Value).References.ShouldHaveSingleItem();
        sent.Id.ShouldBe(saved.IdOf(saved.References.Single()));
        Task<Result<EntityDefinition>> Next(CancellationToken token) => Task.FromResult(Result.Ok(saved));
    }

    [Test]
    public async Task Handle_Page_ShouldDescribeAndKeepOrderAndTotal()
    {
        // Arrange
        var page = new PagedEntityDefinitions([Related("Order"), Related("Invoice")], 7);
        SetupRelated(Result.Ok<IReadOnlyList<EntityDefinition>>([]));

        // Act
        var result = await SendPageAsync(page);

        // Assert
        result.Value.TotalCount.ShouldBe(7);
        result.Value.Items[0].DisplayName.ShouldBe("Order");
        result.Value.Items[1].DisplayName.ShouldBe("Invoice");
        result.Value.Items[0].References.Single().Name.ShouldBe("customer");
    }

    [Test]
    public async Task Handle_PageWhenDescribingFails_ShouldFail()
    {
        // Arrange
        SetupRelated(Result.Fail<IReadOnlyList<EntityDefinition>>("unavailable"));

        // Act
        var result = await SendPageAsync(new PagedEntityDefinitions([Related("Order")], 1));

        // Assert
        result.IsFailed.ShouldBeTrue();
    }

    private static EntityDefinitionDto ToDto(EntityDefinition entity)
    {
        var loggerFactory = new LoggerFactory([NullLoggerProvider.Instance]);
        var config = new MapperConfiguration(AddCoreMappingProfile, loggerFactory);
        return config.CreateMapper().Map<EntityDefinitionDto>(entity);
    }

    private static void AddCoreMappingProfile(IMapperConfigurationExpression config) =>
        config.AddProfile<EntityDefinitionMappingProfile>();

    private Task<Result<EntityDefinition>> SendQueryAsync(Result<EntityDefinition> response)
    {
        var sut = new DescribeRelationshipsBehavior<GetEntityDefinitionQuery>(
            _describer, NullLogger<DescribeRelationshipsBehavior<GetEntityDefinitionQuery>>.Instance);
        return sut.Handle(new GetEntityDefinitionQuery(Guid.CreateVersion7()), Next, CancellationToken.None);

        Task<Result<EntityDefinition>> Next(CancellationToken token) => Task.FromResult(response);
    }

    private Task<Result<PagedEntityDefinitions>> SendPageAsync(PagedEntityDefinitions page)
    {
        var sut = new DescribePagedRelationshipsBehavior(_describer);
        return sut.Handle(new GetEntityDefinitionsQuery(), Next, CancellationToken.None);

        Task<Result<PagedEntityDefinitions>> Next(CancellationToken token) => Task.FromResult(Result.Ok(page));
    }

    private void SetupRelated(Result<IReadOnlyList<EntityDefinition>> related)
    {
        _repository
            .Setup(x => x.GetByIdsAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(related);
    }

    private static EntityDefinition Related(string displayName) =>
        new(references: [CreateSide()]) { Id = Guid.CreateVersion7(), DisplayName = displayName };

    private static EntityReference CreateSide() => new()
    {
        SchemaName = "buyer",
        ReferenceType = EntityReferenceType.ManyToOne,
        RelatedEntityDefinitionId = Guid.CreateVersion7(),
        RelatedEntitySchemaName = "customer"
    };
}