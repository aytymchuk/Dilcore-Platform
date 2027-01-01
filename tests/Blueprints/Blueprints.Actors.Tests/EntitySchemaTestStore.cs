using Dilcore.Blueprints.Core.Abstractions;
using Moq;

namespace Dilcore.Blueprints.Actors.Tests;

internal static class EntitySchemaTestStore
{
    private static int _resolutions;

    public static Mock<IEntityDefinitionRepository> Repository { get; private set; } = new();

    public static int Resolutions => Volatile.Read(ref _resolutions);

    public static void Reset()
    {
        Repository = new Mock<IEntityDefinitionRepository>();
        Interlocked.Exchange(ref _resolutions, 0);
    }

    public static IEntityDefinitionRepository Resolve()
    {
        Interlocked.Increment(ref _resolutions);
        return Repository.Object;
    }
}