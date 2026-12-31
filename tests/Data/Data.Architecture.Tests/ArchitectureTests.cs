using ArchUnitNET.Domain;
using ArchUnitNET.Loader;
using ArchUnitNET.NUnit;
using static ArchUnitNET.Fluent.ArchRuleDefinition;
using Assembly = System.Reflection.Assembly;

namespace Dilcore.Data.Architecture.Tests;

public class ArchitectureTests
{
    private static readonly ArchUnitNET.Domain.Architecture Architecture =
        new ArchLoader().LoadAssemblies(
            Assembly.Load("Data.Core"),
            Assembly.Load("Data.Store"),
            Assembly.Load("Data.Infrastructure"),
            Assembly.Load("Data.WebApi"),
            Assembly.Load("Data.Domain"),
            Assembly.Load("Data.Contracts"),
            Assembly.Load("Data.Actors"),
            Assembly.Load("Data.Actors.Abstractions")
        ).Build();

    private readonly IObjectProvider<IType> _domainLayer =
        Types().That().ResideInNamespace("Dilcore.Data.Domain");

    private readonly IObjectProvider<IType> _contractsLayer =
        Types().That().ResideInNamespace("Dilcore.Data.Contracts");

    private readonly IObjectProvider<IType> _coreLayer =
        Types().That().ResideInNamespace("Dilcore.Data.Core");

    private readonly IObjectProvider<IType> _storeLayer =
        Types().That().ResideInNamespace("Dilcore.Data.Store");

    private readonly IObjectProvider<IType> _infrastructureLayer =
        Types().That().ResideInNamespace("Dilcore.Data.Infrastructure");

    private readonly IObjectProvider<IType> _actorsLayer =
        Types().That().ResideInNamespace("Dilcore.Data.Actors");

    private readonly IObjectProvider<IType> _actorsAbstractionsLayer =
        Types().That().ResideInNamespace("Dilcore.Data.Actors.Abstractions");

    private readonly IObjectProvider<IType> _webApiLayer =
        Types().That().ResideInNamespace("Dilcore.Data.WebApi");

    [Test]
    public void Domain_Should_Not_Depend_On_Any_Other_Layer()
    {
        Types().That().Are(_domainLayer)
            .Should().NotDependOnAny(_contractsLayer)
            .AndShould().NotDependOnAny(_coreLayer)
            .AndShould().NotDependOnAny(_storeLayer)
            .AndShould().NotDependOnAny(_infrastructureLayer)
            .AndShould().NotDependOnAny(_actorsLayer)
            .AndShould().NotDependOnAny(_actorsAbstractionsLayer)
            .AndShould().NotDependOnAny(_webApiLayer)
            .WithoutRequiringPositiveResults()
            .Check(Architecture);
    }

    [Test]
    public void Contracts_Should_Not_Depend_On_Any_Other_Layer()
    {
        Types().That().Are(_contractsLayer)
            .Should().NotDependOnAny(_domainLayer)
            .AndShould().NotDependOnAny(_coreLayer)
            .AndShould().NotDependOnAny(_storeLayer)
            .AndShould().NotDependOnAny(_infrastructureLayer)
            .AndShould().NotDependOnAny(_actorsLayer)
            .AndShould().NotDependOnAny(_actorsAbstractionsLayer)
            .AndShould().NotDependOnAny(_webApiLayer)
            .WithoutRequiringPositiveResults()
            .Check(Architecture);
    }

    [Test]
    public void Core_Should_Only_Depend_On_Domain_Contracts_And_ActorsAbstractions()
    {
        Types().That().Are(_coreLayer)
            .Should().NotDependOnAny(_storeLayer)
            .AndShould().NotDependOnAny(_infrastructureLayer)
            .AndShould().NotDependOnAny(_actorsLayer)
            .AndShould().NotDependOnAny(_webApiLayer)
            .WithoutRequiringPositiveResults()
            .Check(Architecture);
    }

    [Test]
    public void Store_Should_Only_Depend_On_Core_And_Domain()
    {
        Types().That().Are(_storeLayer)
            .Should().NotDependOnAny(_infrastructureLayer)
            .AndShould().NotDependOnAny(_actorsLayer)
            .AndShould().NotDependOnAny(_actorsAbstractionsLayer)
            .AndShould().NotDependOnAny(_webApiLayer)
            .WithoutRequiringPositiveResults()
            .Check(Architecture);
    }

    [Test]
    public void Infrastructure_Should_Only_Depend_On_Core_And_Domain()
    {
        Types().That().Are(_infrastructureLayer)
            .Should().NotDependOnAny(_storeLayer)
            .AndShould().NotDependOnAny(_actorsLayer)
            .AndShould().NotDependOnAny(_actorsAbstractionsLayer)
            .AndShould().NotDependOnAny(_webApiLayer)
            .WithoutRequiringPositiveResults()
            .Check(Architecture);
    }

    [Test]
    public void ActorsAbstractions_Should_Only_Depend_On_Domain()
    {
        Types().That().Are(_actorsAbstractionsLayer)
            .Should().NotDependOnAny(_contractsLayer)
            .AndShould().NotDependOnAny(_coreLayer)
            .AndShould().NotDependOnAny(_storeLayer)
            .AndShould().NotDependOnAny(_infrastructureLayer)
            .AndShould().NotDependOnAny(_actorsLayer)
            .AndShould().NotDependOnAny(_webApiLayer)
            .WithoutRequiringPositiveResults()
            .Check(Architecture);
    }

    [Test]
    public void Actors_Should_Only_Depend_On_Store_And_Abstractions_And_Transitive()
    {
        Types().That().Are(_actorsLayer)
            .Should().NotDependOnAny(_coreLayer)
            .AndShould().NotDependOnAny(_infrastructureLayer)
            .AndShould().NotDependOnAny(_webApiLayer)
            .WithoutRequiringPositiveResults()
            .Check(Architecture);
    }
}