using System.Collections.Concurrent;

namespace Dilcore.Data.Store;

/// <summary>The link indexes this process has already created. The names include the tenant's database.</summary>
public class LinkIndexRegistry
{
    private readonly ConcurrentDictionary<string, bool> _created = new(StringComparer.Ordinal);

    public bool IsCreated(string name) => _created.ContainsKey(name);

    public void Add(string name) => _created.TryAdd(name, true);
}