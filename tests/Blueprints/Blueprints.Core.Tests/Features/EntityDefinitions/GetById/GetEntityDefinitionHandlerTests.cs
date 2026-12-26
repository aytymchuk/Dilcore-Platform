using AutoMapper;
using Dilcore.Blueprints.Core.Features.EntityDefinitions.GetById;

namespace Dilcore.Blueprints.Core.Tests.Features.EntityDefinitions.GetById;

public class GetEntityDefinitionHandlerTests
{
    private EntityDefinitionGrainAccessorFixture _grains = null!;
    private Mock<IEntityDefinitionGrain> _grainMock = null!;
    private Mock<IMapper> _mapperMock = null!;
    private GetEntityDefinitionHandler _sut = null!;

    [SetUp]
    public void Setup()
    {
        _grains = new EntityDefinitionGrainAccessorFixture();
        _grainMock = new Mock<IEntityDefinitionGrain>();
        _mapperMock = new Mock<IMapper>();

        _sut = new GetEntityDefinitionHandler(_grains.Accessor, _mapperMock.Object);
    }

    [Test]
    public async Task Handle_WhenEntityExists_ShouldReturnMappedEntity()
    {
        // Arrange
        var entityId = Guid.CreateVersion7();
        var dto = CreateGrainDto(entityId);
        var expectedEntity = new EntityDefinition(fields: null) { Id = entityId, SchemaName = "myEntity", DisplayName = "My Entity" };

        SetupGrain(entityId, dto);
        _mapperMock
            .Setup(x => x.Map<EntityDefinition>(dto))
            .Returns(expectedEntity);

        // Act
        var result = await _sut.Handle(new GetEntityDefinitionQuery(entityId), CancellationToken.None);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBe(expectedEntity);
    }

    [Test]
    public async Task Handle_WhenEntityDoesNotExist_ShouldReturnNotFoundError()
    {
        // Arrange
        var entityId = Guid.CreateVersion7();

        SetupGrain(entityId, null);

        // Act
        var result = await _sut.Handle(new GetEntityDefinitionQuery(entityId), CancellationToken.None);

        // Assert
        result.IsFailed.ShouldBeTrue();
        result.Errors.ShouldHaveSingleItem().ShouldBeOfType<NotFoundError>().Message.ShouldContain("not found");
    }

    private void SetupGrain(Guid entityId, EntityDefinitionGrainDto? dto)
    {
        _grains.SetupGrain(entityId, _grainMock.Object);

        _grainMock
            .Setup(x => x.GetAsync())
            .ReturnsAsync(dto);
    }

    private static EntityDefinitionGrainDto CreateGrainDto(Guid entityId)
    {
        return new EntityDefinitionGrainDto
        {
            Id = entityId,
            SchemaName = "myEntity",
            DisplayName = "My Entity",
            ETag = 1,
            Fields = [],
            References = [],
            Tags = []
        };
    }
}