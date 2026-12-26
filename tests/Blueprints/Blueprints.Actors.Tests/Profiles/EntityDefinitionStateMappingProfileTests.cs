using AutoMapper;
using Dilcore.Blueprints.Actors.Profiles;
using Dilcore.Blueprints.Domain.Entities;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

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
        var state = EntityDefinitionStateMappingTestData.CreateCustomerState(
            Guid.CreateVersion7(),
            Guid.CreateVersion7(),
            DateTime.UtcNow);

        var domain = _mapper.Map<EntityDefinition>(state);

        EntityDefinitionStateMappingAssertions.AssertCustomerDomain(domain, state);
    }

    [Test]
    public void StateToDomain_ShouldMapSimpleFields()
    {
        var state = EntityDefinitionStateMappingTestData.CreateStateWithEmailField();

        var domain = _mapper.Map<EntityDefinition>(state);

        EntityDefinitionStateMappingAssertions.AssertEmailField(domain);
    }

    [Test]
    public void StateToDomain_ShouldMapComplexFields()
    {
        var state = EntityDefinitionStateMappingTestData.CreateStateWithAddressField();

        var domain = _mapper.Map<EntityDefinition>(state);

        EntityDefinitionStateMappingAssertions.AssertAddressField(domain);
    }

    #endregion

    #region Domain → State

    [Test]
    public void DomainToState_ShouldMapScalarProperties()
    {
        var domain = EntityDefinitionStateMappingTestData.CreateOrderDomain(
            Guid.CreateVersion7(),
            Guid.CreateVersion7(),
            DateTime.UtcNow);

        var state = _mapper.Map<EntityDefinitionState>(domain);

        EntityDefinitionStateMappingAssertions.AssertOrderState(state, domain);
    }

    [Test]
    public void DomainToState_ShouldMapSimpleFields()
    {
        var domain = EntityDefinitionStateMappingTestData.CreatePersonDomain();

        var state = _mapper.Map<EntityDefinitionState>(domain);

        EntityDefinitionStateMappingAssertions.AssertAgeField(state);
    }

    [Test]
    public void DomainToState_ShouldMapComplexFields()
    {
        var domain = EntityDefinitionStateMappingTestData.CreateOrderWithItemsDomain();

        var state = _mapper.Map<EntityDefinitionState>(domain);

        EntityDefinitionStateMappingAssertions.AssertItemsField(state);
    }

    #endregion

    #region Round-trip

    [Test]
    public void RoundTrip_StateToDomainAndBack_ShouldPreserveData()
    {
        var original = EntityDefinitionStateMappingTestData.CreateAccountRoundTripState();

        var domain = _mapper.Map<EntityDefinition>(original);
        var roundTripped = _mapper.Map<EntityDefinitionState>(domain);

        EntityDefinitionStateMappingAssertions.AssertAccountRoundTrip(roundTripped, original);
    }

    [Test]
    public void StateToDomain_ShouldMapReferences()
    {
        var relatedId = Guid.CreateVersion7();
        var state = EntityDefinitionStateMappingTestData.CreateOrderStateWithCustomerReference(relatedId);

        var domain = _mapper.Map<EntityDefinition>(state);

        EntityDefinitionStateMappingAssertions.AssertCustomerReference(domain, relatedId);
    }

    [Test]
    public void DomainToState_ShouldMapReferences()
    {
        var relatedId = Guid.CreateVersion7();
        var domain = EntityDefinitionStateMappingTestData.CreateLineItemDomainWithOrderReference(relatedId);

        var state = _mapper.Map<EntityDefinitionState>(domain);

        EntityDefinitionStateMappingAssertions.AssertOrderReference(state, relatedId);
    }

    #endregion

    private static void AddStateMappingProfile(IMapperConfigurationExpression cfg)
    {
        cfg.AddProfile<EntityDefinitionStateMappingProfile>();
    }
}
