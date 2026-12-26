namespace Dilcore.WebApi.IntegrationTests;

internal sealed record LegacyIndexSeedData(
    string StorageIdentifier,
    string ReusedEmail,
    string ReusedSystemName,
    string ReusedSchemaName)
{
    public static LegacyIndexSeedData Create()
    {
        return new LegacyIndexSeedData(
            $"legacy{Guid.NewGuid():N}",
            $"legacy-{Guid.NewGuid():N}@example.com",
            $"legacy-{Guid.NewGuid():N}",
            $"legacy{Guid.NewGuid():N}");
    }
}
