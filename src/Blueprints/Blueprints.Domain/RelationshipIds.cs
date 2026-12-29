using System.Security.Cryptography;
using System.Text;

namespace Dilcore.Blueprints.Domain;

public static class RelationshipIds
{
    private const int GuidLength = 16;

    /// <summary>The id of a side saved without one. A schema name never changes on its entity, so the id is stable.</summary>
    public static Guid Derive(Guid entityDefinitionId, string schemaName)
    {
        var source = $"{entityDefinitionId:N}/{schemaName.ToUpperInvariant()}";
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(source));

        return new Guid(hash.AsSpan(0, GuidLength));
    }
}