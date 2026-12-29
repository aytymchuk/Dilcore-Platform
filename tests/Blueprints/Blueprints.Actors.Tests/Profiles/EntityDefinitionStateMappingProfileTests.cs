using AutoMapper;
using Dilcore.Blueprints.Actors.Profiles;
using Dilcore.Blueprints.Domain.Entities;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Shouldly;

namespace Dilcore.Blueprints.Actors.Tests.Profiles;

[TestFixture]
public class EntityDefinitionStateMappingProfileTests
{
    private IMapper _mapper = null!;

    [OneTimeSetUp]
    public void OneTimeSetUp()
    {
        var loggerFactory = new LoggerFactory([NullLoggerProvider.Instance]);
        var config = new MapperConfiguration(AddStateMappingProfile, loggerFactory);

        config.AssertConfigurationIsValid();
        _mapper = config.CreateMapper();
    }

    #region State → Domain

    [Test]
    public void StateToDomain_ShouldMapScalarProperties()
    {
        // Arrange
        var state = EntityDefinitionStateMappingTestData.CreateCustomerState(
            Guid.CreateVersion7(),
            Guid.CreateVersion7(),
            DateTime.UtcNow);

        // Act
        var domain = _mapper.Map<EntityDefinition>(state);

        // Assert
        EntityDefinitionStateMappingAssertions.AssertCustomerDomain(domain, state);
    }

    [Test]
    public void StateToDomain_ShouldMapSimpleFields()
    {
        // Arrange
        var state = EntityDefinitionStateMappingTestData.CreateStateWithEmailField();

        // Act
        var domain = _mapper.Map<EntityDefinition>(state);

        // Assert
        EntityDefinitionStateMappingAssertions.AssertEmailField(domain);
    }

    [Test]
    public void StateToDomain_ShouldMapComplexFields()
    {
        // Arrange
        var state = EntityDefinitionStateMappingTestData.CreateStateWithAddressField();

        // Act
        var domain = _mapper.Map<EntityDefinition>(state);

        // Assert
        EntityDefinitionStateMappingAssertions.AssertAddressField(domain);
    }

    #endregion

    #region Domain → State

    [Test]
    public void DomainToState_ShouldMapScalarProperties()
    {
        // Arrange
        var domain = EntityDefinitionStateMappingTestData.CreateOrderDomain(
            Guid.CreateVersion7(),
            Guid.CreateVersion7(),
            DateTime.UtcNow);

        // Act
        var state = _mapper.Map<EntityDefinitionState>(domain);

        // Assert
        EntityDefinitionStateMappingAssertions.AssertOrderState(state, domain);
    }

    [Test]
    public void DomainToState_ShouldMapSimpleFields()
    {
        // Arrange
        var domain = EntityDefinitionStateMappingTestData.CreatePersonDomain();

        // Act
        var state = _mapper.Map<EntityDefinitionState>(domain);

        // Assert
        EntityDefinitionStateMappingAssertions.AssertAgeField(state);
    }

    [Test]
    public void DomainToState_ShouldMapComplexFields()
    {
        // Arrange
        var domain = EntityDefinitionStateMappingTestData.CreateOrderWithItemsDomain();

        // Act
        var state = _mapper.Map<EntityDefinitionState>(domain);

        // Assert
        EntityDefinitionStateMappingAssertions.AssertItemsField(state);
    }

    #endregion

    #region Round-trip

    [Test]
    public void RoundTrip_StateToDomainAndBack_ShouldPreserveData()
    {
        // Arrange
        var original = EntityDefinitionStateMappingTestData.CreateAccountRoundTripState();

        // Act
        var domain = _mapper.Map<EntityDefinition>(original);
        var roundTripped = _mapper.Map<EntityDefinitionState>(domain);

        // Assert
        EntityDefinitionStateMappingAssertions.AssertAccountRoundTrip(roundTripped, original);
    }

    [Test]
    public void StateToDomain_ShouldMapReferences()
    {
        // Arrange
        var relatedId = Guid.CreateVersion7();
        var state = EntityDefinitionStateMappingTestData.CreateOrderStateWithCustomerReference(relatedId);

        // Act
        var domain = _mapper.Map<EntityDefinition>(state);

        // Assert
        EntityDefinitionStateMappingAssertions.AssertCustomerReference(domain, relatedId);
    }

    [TestCase(true)]
    [TestCase(false)]
    [TestCase(null)]
    public void StateToDomainAndBack_ShouldKeepReferenceOwnership(bool? ownsLink)
    {
        // Arrange
        var state = EntityDefinitionStateMappingTestData.CreateOrderStateWithCustomerReference(Guid.CreateVersion7());
        state.References[0] = state.References[0] with { OwnsLink = ownsLink };

        // Act
        var restored = _mapper.Map<EntityDefinitionState>(_mapper.Map<EntityDefinition>(state));

        // Assert
        restored.References[0].OwnsLink.ShouldBe(ownsLink);
    }

    [Test]
    public void DomainToState_ShouldMapReferences()
    {
        // Arrange
        var relatedId = Guid.CreateVersion7();
        var domain = EntityDefinitionStateMappingTestData.CreateLineItemDomainWithOrderReference(relatedId);

        // Act
        var state = _mapper.Map<EntityDefinitionState>(domain);

        // Assert
        EntityDefinitionStateMappingAssertions.AssertOrderReference(state, relatedId);
    }

    #endregion

    private static void AddStateMappingProfile(IMapperConfigurationExpression cfg)
    {
        cfg.AddProfile<EntityDefinitionStateMappingProfile>();
    }
}