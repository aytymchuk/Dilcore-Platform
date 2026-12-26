namespace Dilcore.Tests.Common;

public class ListLoggerProvider(ListLogger logger) : ILoggerProvider
{
    public ILogger CreateLogger(string categoryName) => logger;

    public void Dispose()
    {
        GC.SuppressFinalize(this);
    }
}
