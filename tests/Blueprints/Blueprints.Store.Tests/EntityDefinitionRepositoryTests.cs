using Dilcore.Blueprints.Store.Repositories;
using Dilcore.MongoDB.Abstractions.Repositories;
using Dilcore.MongoDB.Abstractions.Results;
using Dilcore.MultiTenant.Abstractions;
using Dilcore.Results.Abstractions;

namespace Dilcore.Blueprints.Store.Tests;

[TestFixture]
public class EntityDefinitionRepositoryTests
{
    [Test]
    public async Task StoreAsync_WhenDuplicateKey_ReturnsConflictError()
    {
        // Arrange
        var repository = new Mock<IGenericRepository<EntityDefinitionDocument>>();
        var mapper = new Mock<IMapper>();
        var entity = CreateCustomer();
        SetupCustomerDocument(mapper, entity);
        SetupDuplicateKey(repository);

        var sut = CreateRepository(repository, mapper);

        // Act
        var result = await sut.StoreAsync(entity);

        // Assert
        result.IsFailed.ShouldBeTrue();
        result.Errors.ShouldHaveSingleItem().ShouldBeOfType<ConflictError>().Message.ShouldContain("customer");
    }

    private static EntityDefinition CreateCustomer()
    {
        return new EntityDefinition { DisplayName = "Customer", SchemaName = "customer" };
    }

    private static void SetupCustomerDocument(Mock<IMapper> mapper, EntityDefinition entity)
    {
        mapper
            .Setup(x => x.Map<EntityDefinitionDocument>(entity))
            .Returns(new EntityDefinitionDocument
            {
                SchemaName = "customer",
                DisplayName = "Customer"
            });
    }

    private static void SetupDuplicateKey(Mock<IGenericRepository<EntityDefinitionDocument>> repository)
    {
        repository
            .Setup(x => x.StoreAsync(It.IsAny<EntityDefinitionDocument>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Fail<EntityDefinitionDocument>(new DuplicateKeyError()));
    }

    private static EntityDefinitionRepository CreateRepository(
        Mock<IGenericRepository<EntityDefinitionDocument>> repository,
        Mock<IMapper> mapper)
    {
        var tenantContextResolver = new Mock<ITenantContextResolver>();
        ITenantContext? tenantContext = null;
        tenantContextResolver.Setup(x => x.TryResolve(out tenantContext)).Returns(false);

        return new EntityDefinitionRepository(
            repository.Object,
            mapper.Object,
            tenantContextResolver.Object,
            Mock.Of<IMongoDbCollectionFactory>(),
            new BlueprintsIndexInitializer(NullLogger<BlueprintsIndexInitializer>.Instance));
    }
}