using Dilcore.Data.Core.Abstractions;
using Moq;

namespace Dilcore.Data.Actors.Tests;

internal static class DataActorsTestStore
{
    private static int _resolutions;

    public static Mock<IRecordRepository> Repository { get; private set; } = new();

    public static Mock<IRecordLinkRepository> Links { get; private set; } = new();

    public static ManualTimeProvider Clock { get; private set; } = new();

    public static int Resolutions => Volatile.Read(ref _resolutions);

    public static void Reset()
    {
        Repository = new Mock<IRecordRepository>();
        Links = new Mock<IRecordLinkRepository>();
        Clock = new ManualTimeProvider();
        Interlocked.Exchange(ref _resolutions, 0);
    }

    public static IRecordRepository ResolveRepository()
    {
        Interlocked.Increment(ref _resolutions);
        return Repository.Object;
    }
}